using Avalonia.Data.Converters;
using CNS.Core.Configuration.Abstractions;
using System.Globalization;

namespace CNS.Core.Configuration.Demo.Converters;

/// <summary>
/// 将配置对象转换为 TreeView 子项集合。
/// </summary>
public sealed class ConfigureChildrenConverter : IValueConverter
{
    /// <summary>
    /// 将配置对象转换为子节点列表。
    /// </summary>
    /// <param name="value">当前配置对象。</param>
    /// <param name="targetType">目标类型。</param>
    /// <param name="parameter">附加参数。</param>
    /// <param name="culture">区域文化。</param>
    /// <returns>子节点集合。</returns>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is ICompositeConfigure composite)
            return composite.GetItems();

        return Array.Empty<IConfigure>();
    }

    /// <summary>
    /// 不支持反向转换。
    /// </summary>
    /// <param name="value">值。</param>
    /// <param name="targetType">目标类型。</param>
    /// <param name="parameter">附加参数。</param>
    /// <param name="culture">区域文化。</param>
    /// <returns>不返回值。</returns>
    /// <exception cref="NotSupportedException">总是抛出。</exception>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
