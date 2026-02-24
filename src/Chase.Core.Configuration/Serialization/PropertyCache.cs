using System.Collections.Concurrent;
using System.ComponentModel;
using System.Reflection;
using System.Text.Json.Serialization;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models.Attributes;

namespace Chase.Core.Configuration.Serialization;

/// <summary>
/// 属性缓存 — 缓存 IConfigure 类型的可序列化属性
/// </summary>
internal static class PropertyCache
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> s_cache = new();

    /// <summary>排除的属性名集合</summary>
    private static readonly HashSet<string> s_excludedNames = new(StringComparer.Ordinal)
    {
        nameof(ICompositeConfigure.ItemType),
        "IsDirty",
        "IsValid",
        "ChildCount",
        "Capacity",
        "Count",
    };

    /// <summary>
    /// 获取类型的可序列化属性（带缓存）
    /// </summary>
    public static PropertyInfo[] GetSerializableProperties(Type type)
    {
        return s_cache.GetOrAdd(type, static t => ComputeProperties(t));
    }

    private static PropertyInfo[] ComputeProperties(Type type)
    {
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var result = new List<PropertyInfo>();

        foreach (var prop in properties)
        {
            if (!prop.CanRead) continue;
            if (prop.GetIndexParameters().Length > 0) continue;

            // 排除 [JsonIgnore]
            if (prop.GetCustomAttribute<JsonIgnoreAttribute>() != null) continue;

            // 排除 [ConfigureIgnore]
            if (prop.GetCustomAttribute<ConfigureIgnoreAttribute>() != null) continue;

            // 排除 [ConfigureItems]（子项集合由 $items 处理）
            if (prop.GetCustomAttribute<ConfigureItemsAttribute>() != null) continue;

            // 排除已知内部属性名
            if (s_excludedNames.Contains(prop.Name)) continue;

            result.Add(prop);
        }

        return result.ToArray();
    }

    /// <summary>清除缓存</summary>
    public static void Clear() => s_cache.Clear();
}
