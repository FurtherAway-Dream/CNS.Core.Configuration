using Avalonia.Data.Converters;
using CNS.Core.Configuration.Abstractions;
using System.Collections;
using System.Collections.Specialized;
using System.Globalization;

namespace CNS.Core.Configuration.Demo.Converters;

/// <summary>
/// 将配置对象转换为 TreeView 子项集合。
/// 优先返回 ObservableCollection（实现 INotifyCollectionChanged），
/// 使 Avalonia TreeView 能感知 Replace 策略后的集合变更并自动刷新节点。
/// </summary>
public sealed class ConfigureChildrenConverter : IValueConverter
{
    /// <summary>
    /// 将配置对象转换为子节点集合。
    /// 若子类暴露 ObservableCollection Children 属性（实现 INotifyCollectionChanged），
    /// 则返回该集合；否则回退到 GetItems() 静态快照。
    /// </summary>
    /// <param name="value">当前配置对象。</param>
    /// <param name="targetType">目标类型。</param>
    /// <param name="parameter">附加参数。</param>
    /// <param name="culture">区域文化。</param>
    /// <returns>子节点集合（优先 ObservableCollection，次选 List 快照）。</returns>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is ICompositeConfigure composite)
        {
            // 优先返回 ObservableCollection：Avalonia 订阅 CollectionChanged，
            // Replace 策略（ClearItems+AddItem）触发后 TreeView 节点实时刷新。
            var childrenProp = value.GetType().GetProperty("Children");
            if (childrenProp?.GetValue(value) is IEnumerable observable
                && observable is INotifyCollectionChanged)
                return observable;

            return composite.GetItems();
        }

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
