using System.Collections;
using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using Autofac;
using Autofac.Configuration;
using Microsoft.Extensions.Configuration;

namespace CNS.Core.Configuration.Autofac.Modules;

/// <summary>
/// 通用文件注入模块 — 扫描指定目录的配置文件，通过 Autofac.Configuration 注册实例
/// <para>支持 Unity 风格 <c>constructor</c> 节，按参数名显式声明构造函数参数的值来源</para>
/// <para>语法：<c>array</c>（内联集合）、<c>value</c>（标量/内联对象）、<c>dependency</c>（容器解析）</para>
/// </summary>
public sealed class FileInjectionModule : global::Autofac.Module
{
    private readonly FileInjectionOptions _options;

    // ─── 性能缓存 ───
    private static readonly ConcurrentDictionary<string, Type> s_typeCache = new();
    private static readonly ConcurrentDictionary<Type, Func<object>> s_factoryCache = new();

    /// <summary>初始化文件注入模块。</summary>
    /// <param name="options">文件注入选项</param>
    public FileInjectionModule(FileInjectionOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>使用单目录快捷构造。</summary>
    /// <param name="configPath">配置文件目录</param>
    public FileInjectionModule(string configPath)
        : this(new FileInjectionOptions { Directories = { configPath } })
    {
    }

    /// <inheritdoc />
    protected override void Load(ContainerBuilder builder)
    {
        foreach (var directory in _options.Directories)
        {
            if (!Directory.Exists(directory)) continue;

            var searchOption = _options.Recursive
                ? SearchOption.AllDirectories
                : SearchOption.TopDirectoryOnly;

            foreach (var file in Directory.GetFiles(
                directory, _options.FilePattern, searchOption))
            {
                var config = new ConfigurationBuilder()
                    .AddJsonFile(file, optional: false)
                    .Build();

                var defaultAssembly = config.GetValue<string>("defaultAssembly");
                var components = config.GetSection("components").GetChildren().ToList();
                var standardComponents = new List<IConfigurationSection>();

                foreach (var component in components)
                {
                    if (HasConstructorSection(component))
                        RegisterWithConstructor(builder, component, defaultAssembly);
                    else if (HasPropertyDependencies(component))
                        RegisterWithPropertyInjection(builder, component, defaultAssembly);
                    else
                        standardComponents.Add(component);
                }

                DelegateToConfigurationModule(builder, standardComponents, defaultAssembly);
            }
        }
    }

    // ─── constructor 节检测 ───

    /// <summary>检测组件是否包含 constructor 节</summary>
    private static bool HasConstructorSection(IConfigurationSection component)
    {
        return component.GetSection("constructor").Exists();
    }

    /// <summary>检测 properties 节中是否含有 dependency 子节</summary>
    private static bool HasPropertyDependencies(IConfigurationSection component)
    {
        var props = component.GetSection("properties");
        if (!props.Exists()) return false;

        foreach (var prop in props.GetChildren())
        {
            if (prop.GetSection("dependency").Exists())
                return true;
        }
        return false;
    }

    // ─── constructor 节注册核心 ───

    /// <summary>
    /// 解析 constructor 节，匹配最佳构造函数，注册组件
    /// </summary>
    private static void RegisterWithConstructor(
        ContainerBuilder builder,
        IConfigurationSection component,
        string? defaultAssembly)
    {
        var parentType = LoadType(component["type"]!, defaultAssembly);
        var constructorParams = component.GetSection("constructor").GetChildren().ToList();

        // 收集 JSON 中声明的参数名
        var declaredNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in constructorParams)
        {
            var name = p["param"];
            if (string.IsNullOrEmpty(name))
                throw new InvalidOperationException(
                    $"constructor 节中的参数定义缺少 'param' 名称（类型: {parentType.Name}）");
            declaredNames.Add(name!);
        }

        // 匹配最佳构造函数
        var ctor = FindBestConstructor(parentType, declaredNames);
        var ctorParams = ctor.GetParameters();
        var propertiesSection = component.GetSection("properties");

        // 预解析每个声明参数的值工厂
        var paramFactories = new Dictionary<string, Func<IComponentContext, object?>>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var paramDef in constructorParams)
        {
            var paramName = paramDef["param"]!;
            var paramInfo = ctorParams.First(
                pi => pi.Name!.Equals(paramName, StringComparison.OrdinalIgnoreCase));
            paramFactories[paramName] = ResolveParamValue(paramDef, paramInfo, defaultAssembly);
        }

        var reg = builder.Register(ctx =>
        {
            var args = new object?[ctorParams.Length];
            for (var i = 0; i < ctorParams.Length; i++)
            {
                var pi = ctorParams[i];
                if (paramFactories.TryGetValue(pi.Name!, out var factory))
                    args[i] = factory(ctx);
                else
                    args[i] = ctx.Resolve(pi.ParameterType); // 隐式容器解析
            }
            var instance = ctor.Invoke(args);
            BindNonDependencyProperties(propertiesSection, instance);
            ApplyPropertyDependencies(ctx, instance, propertiesSection, defaultAssembly);
            return instance;
        }).As(parentType);

        ApplyServicesAndScope(reg, component, defaultAssembly);
    }

    // ─── property dependency 注册核心 ───

    /// <summary>
    /// 无 constructor 节但 properties 含 dependency 引用的组件 —
    /// FastCreate → Bind 字面量 → 解析 dependency 属性
    /// </summary>
    private static void RegisterWithPropertyInjection(
        ContainerBuilder builder,
        IConfigurationSection component,
        string? defaultAssembly)
    {
        var parentType = LoadType(component["type"]!, defaultAssembly);
        var propertiesSection = component.GetSection("properties");

        var reg = builder.Register(ctx =>
        {
            var instance = FastCreate(parentType);
            BindNonDependencyProperties(propertiesSection, instance);
            ApplyPropertyDependencies(ctx, instance, propertiesSection, defaultAssembly);
            return instance;
        }).As(parentType);

        ApplyServicesAndScope(reg, component, defaultAssembly);
    }

    /// <summary>
    /// 绑定 properties 中不含 dependency 子节的属性（过滤掉 dependency 属性后再 Bind）
    /// </summary>
    private static void BindNonDependencyProperties(
        IConfigurationSection propertiesSection,
        object instance)
    {
        if (!propertiesSection.Exists()) return;

        // 收集含 dependency 的属性名
        var depKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var prop in propertiesSection.GetChildren())
        {
            if (prop.GetSection("dependency").Exists())
                depKeys.Add(prop.Key);
        }

        if (depKeys.Count == 0)
        {
            // 无 dependency 属性，直接 Bind 全部
            propertiesSection.Bind(instance);
            return;
        }

        // 构建仅含非 dependency 属性的内存配置
        var dict = new Dictionary<string, string?>();
        var basePath = propertiesSection.Path;
        foreach (var pair in propertiesSection.AsEnumerable())
        {
            if (pair.Key == basePath) continue;

            // 提取 properties 下的第一级 key
            var relativePath = pair.Key.Substring(basePath.Length + 1);
            var topKey = relativePath.Contains(':')
                ? relativePath.Substring(0, relativePath.IndexOf(':'))
                : relativePath;

            if (depKeys.Contains(topKey)) continue;

            dict[relativePath] = pair.Value;
        }

        if (dict.Count > 0)
        {
            var filteredConfig = new ConfigurationBuilder()
                .AddInMemoryCollection(dict)
                .Build();
            filteredConfig.Bind(instance);
        }
    }

    /// <summary>
    /// 遍历 properties 中含 dependency 子节的属性，从容器解析并反射设置。
    /// <para>dependency 语法：<c>type</c>（可选，默认属性声明类型）+ <c>key</c>（可选，无键解析）</para>
    /// </summary>
    private static void ApplyPropertyDependencies(
        IComponentContext ctx,
        object instance,
        IConfigurationSection propertiesSection,
        string? defaultAssembly)
    {
        if (!propertiesSection.Exists()) return;

        var instanceType = instance.GetType();

        foreach (var propSection in propertiesSection.GetChildren())
        {
            var depSection = propSection.GetSection("dependency");
            if (!depSection.Exists()) continue;

            var propName = propSection.Key;
            var propInfo = instanceType.GetProperty(propName,
                BindingFlags.Public | BindingFlags.Instance);

            if (propInfo == null || propInfo.GetSetMethod() == null)
                throw new InvalidOperationException(
                    $"{instanceType.Name} 的属性 '{propName}' 不存在或不可写，无法注入 dependency");

            var depTypeName = depSection["type"];
            var depKey = depSection["key"];

            var depType = !string.IsNullOrEmpty(depTypeName)
                ? LoadType(depTypeName!, defaultAssembly)
                : propInfo.PropertyType;

            var resolved = !string.IsNullOrEmpty(depKey)
                ? ctx.ResolveKeyed(depKey!, depType)
                : ctx.Resolve(depType);

            propInfo.SetValue(instance, resolved);
        }
    }

    // ─── 构造函数匹配 ───

    /// <summary>
    /// 按参数名匹配最佳构造函数（贪心：参数最多优先）
    /// <para>要求：构造函数参数名集合 ⊇ declaredParamNames</para>
    /// </summary>
    private static ConstructorInfo FindBestConstructor(
        Type parentType, ISet<string> declaredParamNames)
    {
        var candidates = parentType
            .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .Where(c =>
            {
                var paramNames = new HashSet<string>(
                    c.GetParameters().Select(p => p.Name!),
                    StringComparer.OrdinalIgnoreCase);
                return declaredParamNames.All(n => paramNames.Contains(n));
            })
            .OrderByDescending(c => c.GetParameters().Length)
            .ToList();

        if (candidates.Count == 0)
        {
            var available = parentType
                .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .Select(c => $"  ({string.Join(", ", c.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
            throw new InvalidOperationException(
                $"{parentType.Name} 没有匹配 constructor 节声明参数 [{string.Join(", ", declaredParamNames)}] 的构造函数。" +
                $"可用构造函数:\n{string.Join("\n", available)}");
        }

        return candidates[0];
    }

    // ─── 参数值解析分发 ───

    /// <summary>
    /// 根据 array / value / dependency 分发参数值工厂
    /// </summary>
    private static Func<IComponentContext, object?> ResolveParamValue(
        IConfigurationSection paramDef,
        ParameterInfo paramInfo,
        string? defaultAssembly)
    {
        // 1. array — 内联集合（支持 dependency 引用项）
        if (paramDef.GetSection("array").Exists())
        {
            var elementType = GetCollectionElementType(paramInfo.ParameterType)
                ?? throw new InvalidOperationException(
                    $"参数 '{paramInfo.Name}' 类型 {paramInfo.ParameterType.Name} 不是集合类型，无法使用 array");

            var arraySection = paramDef.GetSection("array");
            var hasDependency = arraySection.GetChildren()
                .Any(item => item.GetSection("dependency").Exists());

            if (hasDependency)
            {
                // 含 dependency 引用 → 延迟解析（需要 IComponentContext）
                var deferredFactory = CreateDeferredArray(arraySection, elementType, defaultAssembly);
                return ctx => deferredFactory(ctx);
            }

            // 纯内联对象 → 立即创建
            var list = CreateInlineArray(arraySection, elementType, defaultAssembly);
            return _ => list;
        }

        // 2. dependency — 从容器解析（单实例）
        if (paramDef.GetSection("dependency").Exists())
        {
            var depSection = paramDef.GetSection("dependency");
            var depTypeName = depSection["type"];
            var depKey = depSection["key"];

            var depType = !string.IsNullOrEmpty(depTypeName)
                ? LoadType(depTypeName!, defaultAssembly)
                : paramInfo.ParameterType;

            if (!string.IsNullOrEmpty(depKey))
                return ctx => ctx.ResolveKeyed(depKey!, depType);
            return ctx => ctx.Resolve(depType);
        }

        // 3. value — 标量或内联对象
        var valueSection = paramDef.GetSection("value");
        if (valueSection.Exists())
        {
            // 3a. 对象（含 type 键）→ 内联实例
            if (valueSection["type"] != null)
            {
                var obj = CreateInlineObject(valueSection, defaultAssembly);
                return _ => obj;
            }

            // 3b. 标量值
            var rawValue = paramDef["value"];
            var converted = Convert.ChangeType(rawValue, paramInfo.ParameterType);
            return _ => converted;
        }

        // 4. 直接标量 value（非 section，如 "value": 5000）
        var directValue = paramDef["value"];
        if (directValue != null)
        {
            var converted = Convert.ChangeType(directValue, paramInfo.ParameterType);
            return _ => converted;
        }

        throw new InvalidOperationException(
            $"constructor 参数 '{paramInfo.Name}' 的定义缺少 array / value / dependency 之一");
    }

    // ─── 内联实例创建 ───

    /// <summary>创建内联集合（array 节）</summary>
    private static IList CreateInlineArray(
        IConfigurationSection arraySection,
        Type elementType,
        string? defaultAssembly)
    {
        var listType = typeof(List<>).MakeGenericType(elementType);
        var list = (IList)System.Activator.CreateInstance(listType)!;

        foreach (var item in arraySection.GetChildren())
        {
            var itemTypeName = item["type"];
            var itemType = !string.IsNullOrEmpty(itemTypeName)
                ? LoadType(itemTypeName!, defaultAssembly)
                : elementType;
            var child = FastCreate(itemType);
            item.GetSection("properties").Bind(child);
            list.Add(child);
        }
        return list;
    }

    /// <summary>
    /// 创建延迟数组工厂 — array 子项可混合内联对象与 dependency 引用
    /// <para>每个子项含 <c>dependency</c> 节时从容器解析，否则 FastCreate + Bind</para>
    /// </summary>
    private static Func<IComponentContext, IList> CreateDeferredArray(
        IConfigurationSection arraySection,
        Type elementType,
        string? defaultAssembly)
    {
        var items = arraySection.GetChildren().ToList();
        // 预编译每个子项的解析器
        var resolvers = new List<Func<IComponentContext, object>>(items.Count);

        foreach (var item in items)
        {
            var depSection = item.GetSection("dependency");
            if (depSection.Exists())
            {
                // dependency 引用 → 延迟从容器解析
                var depKey = depSection["key"];
                var depTypeName = depSection["type"];
                var depType = !string.IsNullOrEmpty(depTypeName)
                    ? LoadType(depTypeName!, defaultAssembly)
                    : elementType;

                if (!string.IsNullOrEmpty(depKey))
                {
                    var capturedKey = depKey!;
                    var capturedType = depType;
                    resolvers.Add(ctx => ctx.ResolveKeyed(capturedKey, capturedType));
                }
                else
                {
                    var capturedType = depType;
                    resolvers.Add(ctx => ctx.Resolve(capturedType));
                }
            }
            else
            {
                // 内联对象 → 立即创建，运行时直接返回
                var itemTypeName = item["type"];
                var itemType = !string.IsNullOrEmpty(itemTypeName)
                    ? LoadType(itemTypeName!, defaultAssembly)
                    : elementType;
                var child = FastCreate(itemType);
                item.GetSection("properties").Bind(child);
                resolvers.Add(_ => child);
            }
        }

        var capturedElementType = elementType;
        return ctx =>
        {
            var listType = typeof(List<>).MakeGenericType(capturedElementType);
            var list = (IList)System.Activator.CreateInstance(listType)!;
            foreach (var resolver in resolvers)
                list.Add(resolver(ctx));
            return list;
        };
    }

    /// <summary>创建内联单对象（value 节含 type）</summary>
    private static object CreateInlineObject(
        IConfigurationSection valueSection,
        string? defaultAssembly)
    {
        var type = LoadType(valueSection["type"]!, defaultAssembly);
        var obj = FastCreate(type);
        valueSection.GetSection("properties").Bind(obj);
        return obj;
    }

    // ─── 标准组件委托 ───

    /// <summary>将无 constructor 节的组件委托给 ConfigurationModule</summary>
    private static void DelegateToConfigurationModule(
        ContainerBuilder builder,
        List<IConfigurationSection> standardComponents,
        string? defaultAssembly)
    {
        if (standardComponents.Count == 0) return;

        var dict = new Dictionary<string, string?>();
        if (!string.IsNullOrEmpty(defaultAssembly))
            dict["defaultAssembly"] = defaultAssembly;

        for (var i = 0; i < standardComponents.Count; i++)
        {
            var prefix = $"components:{i}";
            var sectionPath = standardComponents[i].Path;
            foreach (var pair in standardComponents[i].AsEnumerable())
            {
                // 跳过 section 自身（value 为 null 的根节点）
                if (pair.Key == sectionPath)
                    continue;

                // 去掉原始路径前缀，保留相对路径
                var relativeKey = pair.Key.Substring(sectionPath.Length + 1);
                dict[$"{prefix}:{relativeKey}"] = pair.Value;
            }
        }

        var otherConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(dict)
            .Build();
        builder.RegisterModule(new ConfigurationModule(otherConfig));
    }

    // ─── 公共工具方法 ───

    /// <summary>从泛型集合类型中提取元素类型 T</summary>
    private static Type? GetCollectionElementType(Type type)
    {
        if (type.IsArray)
            return type.GetElementType();

        if (type.IsGenericType)
        {
            var def = type.GetGenericTypeDefinition();
            if (def == typeof(IEnumerable<>) || def == typeof(IList<>) ||
                def == typeof(ICollection<>) || def == typeof(List<>) ||
                def == typeof(IReadOnlyList<>) || def == typeof(IReadOnlyCollection<>))
            {
                return type.GetGenericArguments()[0];
            }
        }

        foreach (var iface in type.GetInterfaces())
        {
            if (iface.IsGenericType &&
                iface.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                return iface.GetGenericArguments()[0];
            }
        }
        return null;
    }

    /// <summary>应用 services 和 instanceScope 到注册</summary>
    private static void ApplyServicesAndScope(
        global::Autofac.Builder.IRegistrationBuilder<object,
            global::Autofac.Builder.SimpleActivatorData,
            global::Autofac.Builder.SingleRegistrationStyle> reg,
        IConfigurationSection parentSection,
        string? defaultAssembly)
    {
        foreach (var svc in parentSection.GetSection("services").GetChildren())
        {
            var svcType = LoadType(svc["type"]!, defaultAssembly);
            var key = svc["key"];
            if (!string.IsNullOrEmpty(key))
                reg.Keyed(key!, svcType);
            else
                reg.As(svcType);
        }

        var scope = parentSection["instanceScope"]?
            .Replace("-", "").Replace("_", "");
        if ("singleinstance".Equals(scope, StringComparison.OrdinalIgnoreCase))
            reg.SingleInstance();
        else if ("instanceperlifetimescope".Equals(scope, StringComparison.OrdinalIgnoreCase))
            reg.InstancePerLifetimeScope();
    }

    /// <summary>加载类型（支持 defaultAssembly 短名称）</summary>
    private static Type LoadType(string typeName, string? defaultAssembly)
    {
        var fullName = !typeName.Contains(',') && !string.IsNullOrEmpty(defaultAssembly)
            ? $"{typeName}, {defaultAssembly}"
            : typeName;
        return s_typeCache.GetOrAdd(fullName, static name =>
            Type.GetType(name, throwOnError: true)!);
    }

    /// <summary>编译委托工厂，性能接近 new T()</summary>
    private static object FastCreate(Type type)
    {
        var factory = s_factoryCache.GetOrAdd(type, static t =>
        {
            var ctor = t.GetConstructor(Type.EmptyTypes)
                ?? throw new InvalidOperationException($"{t.Name} 缺少无参构造函数");
            return Expression.Lambda<Func<object>>(Expression.New(ctor)).Compile();
        });
        return factory();
    }
}
