using CNS.Core.Configuration.Models;

namespace CNS.Core.Configuration.Demo.ViewModels.Items;

/// <summary>
/// ConfigDifference 的 UI 展示包装
/// </summary>
public sealed class DiffItem
{
    /// <summary>配置节名称</summary>
    public string SectionName { get; init; } = string.Empty;

    /// <summary>属性路径</summary>
    public string PropertyPath { get; init; } = string.Empty;

    /// <summary>差异类型</summary>
    public string DiffType { get; init; } = string.Empty;

    /// <summary>旧值</summary>
    public string OldValue { get; init; } = string.Empty;

    /// <summary>新值</summary>
    public string NewValue { get; init; } = string.Empty;

    /// <summary>从 ConfigDifference 创建</summary>
    public static DiffItem FromDifference(ConfigDifference diff) => new()
    {
        SectionName = diff.SectionName,
        PropertyPath = diff.PropertyPath,
        DiffType = diff.DiffType.ToString(),
        OldValue = diff.OldValue?.ToString() ?? "(null)",
        NewValue = diff.NewValue?.ToString() ?? "(null)",
    };
}
