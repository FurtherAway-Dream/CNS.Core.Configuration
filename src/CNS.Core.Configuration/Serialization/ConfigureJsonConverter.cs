using System.Text.Json;
using System.Text.Json.Serialization;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;

namespace CNS.Core.Configuration.Serialization;

/// <summary>
/// IConfigure 专用 JSON 转换器
/// <para>处理 $type 多态、$items 子节点、$ref 循环引用</para>
/// </summary>
public sealed class ConfigureJsonConverter : JsonConverter<IConfigure>
{
    /// <summary>JSON 嵌套深度上限，防止循环引用导致栈溢出</summary>
    private const int MaxDepth = 32;
    private const string TypeProperty = "$type";
    private const string ItemsProperty = "$items";
    private const string RefProperty = "$ref";

    [ThreadStatic]
    private static HashSet<Guid>? t_serializingKeys;

    [ThreadStatic]
    private static Dictionary<Guid, IConfigure>? t_deserializedRefs;

    /// <summary>当前反序列化过程中积累的警告（ThreadStatic）</summary>
    [ThreadStatic]
    private static List<DeserializationWarning>? t_warnings;

    /// <summary>当前反序列化过程中跳过的节数量（ThreadStatic）</summary>
    [ThreadStatic]
    private static int t_skippedSections;

    private readonly Dictionary<string, Type> _typeCache = new(StringComparer.Ordinal);

    /// <summary>注册已知类型（用于反序列化）</summary>
    public void RegisterType(Type type)
    {
        var typeName = GetTypeName(type);
        _typeCache[typeName] = type;
    }

    /// <summary>注册多个已知类型</summary>
    public void RegisterTypes(IEnumerable<Type> types)
    {
        foreach (var type in types)
            RegisterType(type);
    }

    /// <summary>开始一次反序列化会话，初始化诊断收集器</summary>
    internal static void BeginDeserialization()
    {
        t_warnings = new List<DeserializationWarning>();
        t_skippedSections = 0;
    }

    /// <summary>结束反序列化会话，返回诊断结果</summary>
    internal static (IReadOnlyList<DeserializationWarning> Warnings, int SkippedSections) EndDeserialization()
    {
        var warnings = t_warnings ?? new List<DeserializationWarning>();
        var skipped = t_skippedSections;
        return (warnings, skipped);
    }

    /// <inheritdoc />
    public override bool CanConvert(Type typeToConvert)
    {
        return typeof(IConfigure).IsAssignableFrom(typeToConvert);
    }

    /// <inheritdoc />
    public override IConfigure? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException("期望 JSON 对象");

        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;

        // 处理 $ref
        if (root.TryGetProperty(RefProperty, out var refElement))
        {
            var refKey = Guid.Parse(refElement.GetString()!);
            t_deserializedRefs ??= new Dictionary<Guid, IConfigure>();
            return t_deserializedRefs.TryGetValue(refKey, out var refObj) ? refObj : null;
        }

        // 获取 $type
        if (!root.TryGetProperty(TypeProperty, out var typeElement))
            throw new JsonException("缺少 $type 属性");

        var typeName = typeElement.GetString()!;
        var actualType = ResolveType(typeName);
        if (actualType == null)
        {
            // C3: 记录跳过的节，不静默消失
            t_skippedSections++;
            (t_warnings ??= new List<DeserializationWarning>()).Add(new DeserializationWarning
            {
                Message = $"反序列化时无法解析类型 '{typeName}'，已跳过该节",
                TypeName = typeName,
            });
            return null;
        }

        // 创建实例
        var instance = (IConfigure)Activator.CreateInstance(actualType)!;

        // 反序列化属性
        var properties = PropertyCache.GetSerializableProperties(actualType);
        foreach (var prop in properties)
        {
            if (!prop.CanWrite) continue;
            var propName = prop.Name;

            if (!root.TryGetProperty(propName, out var propElement)) continue;

            try
            {
                if (typeof(IConfigure).IsAssignableFrom(prop.PropertyType))
                {
                    // IConfigure 类型属性递归反序列化（使用 JsonElement.Deserialize 让 JsonSerializer 正确管理 reader 状态）
                    var child = propElement.Deserialize(prop.PropertyType, options) as IConfigure;
                    prop.SetValue(instance, child);
                }
                else
                {
                    var value = JsonSerializer.Deserialize(propElement.GetRawText(), prop.PropertyType, options);
                    prop.SetValue(instance, value);
                }
            }
            catch (Exception ex)
            {
                // C1: 属性反序列化失败时记录警告，保持默认值
                (t_warnings ??= new List<DeserializationWarning>()).Add(new DeserializationWarning
                {
                    Message = $"类型 '{actualType.Name}' 的属性 '{propName}' 反序列化失败（{ex.GetType().Name}: {ex.Message}），保持默认值",
                    TypeName = actualType.FullName,
                    PropertyName = propName,
                });
            }
        }

        // 反序列化 $items（ICompositeConfigure）
        if (instance is ICompositeConfigure composite && root.TryGetProperty(ItemsProperty, out var itemsElement))
        {
            if (itemsElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var itemElement in itemsElement.EnumerateArray())
                {
                    try
                    {
                        // 使用 JsonElement.Deserialize 让 JsonSerializer 正确管理 reader 状态，避免 TokenType.None 问题
                        var child = itemElement.Deserialize<IConfigure>(options);
                        if (child != null)
                            composite.AddItem(child);
                        // child == null 说明已由 C3 逻辑处理（记录了警告），无需额外记录
                    }
                    catch (Exception ex)
                    {
                        // C2: 子节点反序列化失败时记录警告，跳过该子节点
                        (t_warnings ??= new List<DeserializationWarning>()).Add(new DeserializationWarning
                        {
                            Message = $"类型 '{actualType.Name}' 的 $items 中某子节点反序列化失败（{ex.GetType().Name}: {ex.Message}），已跳过",
                            TypeName = actualType.FullName,
                        });
                    }
                }
            }
        }

        // 注册引用
        t_deserializedRefs ??= new Dictionary<Guid, IConfigure>();
        t_deserializedRefs[instance.Key] = instance;

        return instance;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, IConfigure value, JsonSerializerOptions options)
    {
        WriteCore(writer, value, options, 0);
    }

    private void WriteCore(Utf8JsonWriter writer, IConfigure value, JsonSerializerOptions options, int depth)
    {
        if (depth > MaxDepth)
            throw new JsonException($"序列化深度超过限制 ({MaxDepth})");

        // 循环引用检测
        t_serializingKeys ??= new HashSet<Guid>();
        if (!t_serializingKeys.Add(value.Key))
        {
            // 循环引用，写 $ref
            writer.WriteStartObject();
            writer.WriteString(RefProperty, value.Key.ToString("N"));
            writer.WriteEndObject();
            return;
        }

        try
        {
            writer.WriteStartObject();

            // 写 $type
            writer.WriteString(TypeProperty, GetTypeName(value.GetType()));

            // 写属性
            var properties = PropertyCache.GetSerializableProperties(value.GetType());
            foreach (var prop in properties)
            {
                var propValue = prop.GetValue(value);

                if (propValue is IConfigure configProp)
                {
                    writer.WritePropertyName(prop.Name);
                    WriteCore(writer, configProp, options, depth + 1);
                }
                else
                {
                    writer.WritePropertyName(prop.Name);
                    JsonSerializer.Serialize(writer, propValue, prop.PropertyType, options);
                }
            }

            // 写 $items（ICompositeConfigure）
            if (value is ICompositeConfigure composite)
            {
                writer.WriteStartArray(ItemsProperty);
                foreach (var item in composite.GetItems())
                {
                    WriteCore(writer, item, options, depth + 1);
                }
                writer.WriteEndArray();
            }

            writer.WriteEndObject();
        }
        finally
        {
            t_serializingKeys.Remove(value.Key);
        }
    }

    private Type? ResolveType(string typeName)
    {
        if (_typeCache.TryGetValue(typeName, out var cached))
            return cached;

        // 尝试从已加载程序集中查找
        var parts = typeName.Split(new[] { ", " }, 2, StringSplitOptions.None);
        if (parts.Length == 2)
        {
            var fullName = parts[0];
            var assemblyName = parts[1];

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name == assemblyName)
                {
                    var type = assembly.GetType(fullName);
                    if (type != null)
                    {
                        _typeCache[typeName] = type;
                        return type;
                    }
                }
            }
        }

        return null;
    }

    private static string GetTypeName(Type type)
    {
        return $"{type.FullName}, {type.Assembly.GetName().Name}";
    }

    /// <summary>清除线程本地状态（序列化/反序列化完成后调用）</summary>
    public static void ClearThreadState()
    {
        t_serializingKeys?.Clear();
        t_deserializedRefs?.Clear();
        t_warnings = null;
        t_skippedSections = 0;
    }
}


