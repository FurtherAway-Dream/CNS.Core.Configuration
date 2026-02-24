using System.Text.Json;
using System.Text.Json.Serialization;
using Chase.Core.Configuration.Abstractions;

namespace Chase.Core.Configuration.Serialization;

/// <summary>
/// IConfigure 专用 JSON 转换器
/// <para>处理 $type 多态、$items 子节点、$ref 循环引用</para>
/// </summary>
public sealed class ConfigureJsonConverter : JsonConverter<IConfigure>
{
    private const int MaxDepth = 32;
    private const string TypeProperty = "$type";
    private const string ItemsProperty = "$items";
    private const string RefProperty = "$ref";

    [ThreadStatic]
    private static HashSet<Guid>? t_serializingKeys;

    [ThreadStatic]
    private static Dictionary<Guid, IConfigure>? t_deserializedRefs;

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
            return null; // 类型不存在，跳过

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
                    // IConfigure 类型属性递归反序列化
                    var rawJson = propElement.GetRawText();
                    var childReader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(rawJson));
                    var child = Read(ref childReader, prop.PropertyType, options);
                    prop.SetValue(instance, child);
                }
                else
                {
                    var value = JsonSerializer.Deserialize(propElement.GetRawText(), prop.PropertyType, options);
                    prop.SetValue(instance, value);
                }
            }
            catch
            {
                // 类型不匹配或转换失败，保持默认值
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
                        var rawJson = itemElement.GetRawText();
                        var itemReader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(rawJson));
                        var child = Read(ref itemReader, typeof(IConfigure), options);
                        if (child != null)
                            composite.AddItem(child);
                    }
                    catch
                    {
                        // 跳过无法反序列化的子项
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
    }
}
