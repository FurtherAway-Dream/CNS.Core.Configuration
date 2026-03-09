using System.Globalization;
using System.Reflection;
using CNS.Core.Configuration.Demo.ViewModels.Items;

namespace CNS.Core.Configuration.Demo.Services;

/// <summary>
/// 反射属性表格构建器。
/// </summary>
public sealed class ReflectionPropertyGridBuilder
{
    /// <summary>
    /// 根据目标对象构建属性表格项集合。
    /// </summary>
    /// <param name="target">目标配置对象。</param>
    /// <returns>属性表格项集合。</returns>
    public List<PropertyGridItem> Build(object? target)
    {
        if (target == null) return [];

        var items = new List<PropertyGridItem>();
        var properties = target.GetType()
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(static p => p.CanRead && p.GetIndexParameters().Length == 0)
            .OrderBy(static p => p.Name);

        foreach (var property in properties)
        {
            var isReadOnly = !property.CanWrite || !IsEditableType(property.PropertyType);
            var displayValue = SafeToString(property.GetValue(target));

            items.Add(new PropertyGridItem(
                property.Name,
                property.PropertyType.Name,
                displayValue,
                isReadOnly,
                newValue => Apply(target, property, newValue, isReadOnly)));
        }

        return items;
    }

    private static string? Apply(object target, PropertyInfo property, string? value, bool isReadOnly)
    {
        if (isReadOnly)
            return null;

        try
        {
            var converted = ConvertFromString(property.PropertyType, value);
            property.SetValue(target, converted);
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    private static object? ConvertFromString(Type type, string? value)
    {
        if (type == typeof(string))
            return value ?? string.Empty;

        if (string.IsNullOrWhiteSpace(value))
            return type.IsValueType ? Activator.CreateInstance(type) : null;

        var underlying = Nullable.GetUnderlyingType(type) ?? type;

        if (underlying.IsEnum)
            return Enum.Parse(underlying, value, ignoreCase: true);

        if (underlying == typeof(Guid))
            return Guid.Parse(value);

        if (underlying == typeof(DateTime))
            return DateTime.Parse(value, CultureInfo.InvariantCulture);

        if (underlying == typeof(TimeSpan))
            return TimeSpan.Parse(value, CultureInfo.InvariantCulture);

        return Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture);
    }

    private static bool IsEditableType(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        return underlying.IsPrimitive
               || underlying.IsEnum
               || underlying == typeof(string)
               || underlying == typeof(decimal)
               || underlying == typeof(Guid)
               || underlying == typeof(DateTime)
               || underlying == typeof(TimeSpan);
    }

    private static string? SafeToString(object? value)
    {
        if (value == null) return null;
        return value switch
        {
            DateTime dt => dt.ToString("O", CultureInfo.InvariantCulture),
            TimeSpan ts => ts.ToString(),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture),
        };
    }
}
