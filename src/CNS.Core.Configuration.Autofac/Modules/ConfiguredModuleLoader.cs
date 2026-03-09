using System;
using System.IO;
using System.Reflection;
using Autofac;
using Module = Autofac.Module;

namespace CNS.Core.Configuration.Autofac.Modules;

/// <summary>
/// 按配置加载模块程序集并完成注册。
/// </summary>
public static class ConfiguredModuleLoader
{
    /// <summary>
    /// 加载并注册外部模块。
    /// </summary>
    /// <param name="builder">容器构建器</param>
    /// <param name="options">模块加载选项</param>
    /// <param name="baseDirectory">应用根目录</param>
    public static void LoadAndRegister(
        ContainerBuilder builder,
        ModuleLoadingOptions options,
        string baseDirectory)
    {
        if (builder == null) throw new ArgumentNullException(nameof(builder));
        if (options == null) throw new ArgumentNullException(nameof(options));
        if (baseDirectory == null) throw new ArgumentNullException(nameof(baseDirectory));

        if (options.Assemblies.Count == 0)
            return;

        foreach (var assemblyName in options.Assemblies
                     .Where(static n => !string.IsNullOrWhiteSpace(n))
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var assemblyPath = ResolveAssemblyPath(
                assemblyName,
                options.SearchDirectories,
                baseDirectory);

            if (assemblyPath is null)
            {
                if (options.AllowPartialLoad)
                    continue;

                throw new InvalidOperationException(
                    $"模块文件未找到: {assemblyName}; 扫描目录: {string.Join(", ", options.SearchDirectories)}");
            }

            var assembly = LoadAssembly(assemblyPath, options.AllowPartialLoad);
            if (assembly is null)
                continue;

            RegisterBootstrappers(builder, assembly, options.AllowPartialLoad);
            RegisterAutofacModules(builder, assembly, options.AllowPartialLoad);
        }
    }

    private static string? ResolveAssemblyPath(
        string assemblyName,
        IReadOnlyList<string> searchDirectories,
        string baseDirectory)
    {
        foreach (var directory in searchDirectories)
        {
            if (string.IsNullOrWhiteSpace(directory))
                continue;

            var directoryPath = Path.IsPathRooted(directory)
                ? Path.GetFullPath(directory)
                : Path.GetFullPath(Path.Combine(baseDirectory, directory));

            var candidatePath = Path.Combine(directoryPath, assemblyName);
            if (File.Exists(candidatePath))
                return candidatePath;
        }

        return null;
    }

    private static Assembly? LoadAssembly(
        string assemblyPath,
        bool allowPartialLoad)
    {
        try
        {
            return Assembly.LoadFrom(assemblyPath);
        }
        catch (Exception ex)
        {
            if (allowPartialLoad)
                return null;

            throw new InvalidOperationException(
                $"加载模块程序集失败: {Path.GetFileName(assemblyPath)}; 路径: {assemblyPath}",
                ex);
        }
    }

    private static void RegisterBootstrappers(
        ContainerBuilder builder,
        Assembly assembly,
        bool allowPartialLoad)
    {
        foreach (var type in GetLoadableTypes(assembly, allowPartialLoad)
                     .Where(static t => typeof(IModuleBootstrapper).IsAssignableFrom(t))
                     .Where(static t => t is { IsAbstract: false, IsInterface: false }))
        {
            try
            {
                var bootstrapper = (IModuleBootstrapper)CreateInstance(type);
                bootstrapper.Configure(builder);
            }
            catch (Exception ex)
            {
                if (allowPartialLoad)
                    continue;

                throw new InvalidOperationException(
                    $"执行模块引导器失败: {type.FullName}; 程序集: {assembly.GetName().Name}",
                    ex);
            }
        }
    }

    private static void RegisterAutofacModules(
        ContainerBuilder builder,
        Assembly assembly,
        bool allowPartialLoad)
    {
        foreach (var type in GetLoadableTypes(assembly, allowPartialLoad)
                     .Where(static t => typeof(Module).IsAssignableFrom(t))
                     .Where(static t => t is { IsAbstract: false, IsInterface: false }))
        {
            try
            {
                var module = CreateModuleInstance(type);
                builder.RegisterModule(module);
            }
            catch (Exception ex)
            {
                if (allowPartialLoad)
                    continue;

                throw new InvalidOperationException(
                    $"注册 Autofac 模块失败: {type.FullName}; 程序集: {assembly.GetName().Name}",
                    ex);
            }
        }
    }

    private static IEnumerable<Type> GetLoadableTypes(
        Assembly assembly,
        bool allowPartialLoad)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            if (allowPartialLoad)
                return ex.Types.OfType<Type>();

            throw new InvalidOperationException(
                $"枚举模块类型失败: 程序集 {assembly.GetName().Name}",
                ex);
        }
    }

    private static Module CreateModuleInstance(Type moduleType)
    {
        return (Module)CreateInstance(moduleType);
    }

    private static object CreateInstance(Type type)
    {
        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (constructors.Length == 0)
            throw new InvalidOperationException($"类型无可用构造函数: {type.FullName}");

        var ctor = constructors
            .OrderBy(static c => c.GetParameters().Length)
            .First();

        var args = ctor.GetParameters()
            .Select(CreateConstructorArgument)
            .ToArray();

        return ctor.Invoke(args);
    }

    private static object? CreateConstructorArgument(ParameterInfo parameter)
    {
        if (parameter.HasDefaultValue)
            return parameter.DefaultValue is DBNull ? null : parameter.DefaultValue;

        var type = parameter.ParameterType;
        if (type.IsValueType)
            return Activator.CreateInstance(type);

        if (type.IsArray)
            return Array.CreateInstance(type.GetElementType()!, 0);

        if (type.GetConstructor(Type.EmptyTypes) != null)
            return Activator.CreateInstance(type);

        throw new InvalidOperationException(
            $"无法创建模块构造参数: {parameter.Name} ({type.FullName})");
    }
}
