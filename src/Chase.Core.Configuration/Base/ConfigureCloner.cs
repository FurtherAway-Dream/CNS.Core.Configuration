using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models.Attributes;

namespace Chase.Core.Configuration.Base;

/// <summary>
/// 配置节深拷贝工具
/// <para>基于 System.Text.Json 序列化/反序列化实现深拷贝</para>
/// </summary>
public static class ConfigureCloner
{
    private static readonly JsonSerializerOptions s_cloneOptions = CreateCloneOptions();

    private static JsonSerializerOptions CreateCloneOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNamingPolicy = null,
        };
        return options;
    }

    /// <summary>
    /// 深拷贝配置节（基于反射属性复制）
    /// </summary>
    /// <typeparam name="T">配置节类型</typeparam>
    /// <param name="source">源对象</param>
    /// <returns>深拷贝副本</returns>
    public static T DeepClone<T>(T source) where T : ConfigureBase
    {
        var type = source.GetType();
        var clone = (T)Activator.CreateInstance(type)!;

        CopyProperties(source, clone, type);

        // 复制 ICompositeConfigure 子项
        if (source is ICompositeConfigure sourceComposite && clone is ICompositeConfigure cloneComposite)
        {
            cloneComposite.ClearItems();
            foreach (var item in sourceComposite.GetItems())
            {
                if (item is ConfigureBase configItem)
                {
                    var clonedItem = configItem.Clone();
                    cloneComposite.AddItem(clonedItem);
                }
            }
        }

        clone.ClearDirty();
        return clone;
    }

    /// <summary>
    /// 将源对象的属性值复制到目标对象
    /// </summary>
    public static void CopyProperties(object source, object destination, Type? type = null)
    {
        type ??= source.GetType();
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var prop in properties)
        {
            if (!prop.CanRead || !prop.CanWrite) continue;
            if (prop.GetCustomAttribute<ConfigureIgnoreAttribute>() != null) continue;
            if (prop.GetCustomAttribute<ConfigureItemsAttribute>() != null) continue;
            if (prop.GetCustomAttribute<JsonIgnoreAttribute>() != null) continue;

            // 跳过索引器
            if (prop.GetIndexParameters().Length > 0) continue;

            try
            {
                var value = prop.GetValue(source);

                if (value == null)
                {
                    prop.SetValue(destination, null);
                    continue;
                }

                // 值类型和字符串直接复制
                var propType = prop.PropertyType;
                if (propType.IsValueType || propType == typeof(string))
                {
                    prop.SetValue(destination, value);
                    continue;
                }

                // IConfigure 类型属性递归克隆
                if (value is ConfigureBase configValue)
                {
                    prop.SetValue(destination, configValue.Clone());
                    continue;
                }

                // 其他引用类型尝试 JSON 往返
                var json = JsonSerializer.Serialize(value, propType, s_cloneOptions);
                var cloned = JsonSerializer.Deserialize(json, propType, s_cloneOptions);
                prop.SetValue(destination, cloned);
            }
            catch
            {
                // 复制失败时保持目标默认值
            }
        }
    }
}
