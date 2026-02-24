namespace Chase.Core.Configuration.Models;

/// <summary>配置差异</summary>
public sealed class ConfigDifference
{
    /// <summary>配置节名称</summary>
    public required string SectionName { get; init; }

    /// <summary>配置节键</summary>
    public Guid SectionKey { get; init; }

    /// <summary>属性路径</summary>
    public required string PropertyPath { get; init; }

    /// <summary>差异类型</summary>
    public DifferenceType DiffType { get; init; }

    /// <summary>旧值</summary>
    public object? OldValue { get; init; }

    /// <summary>新值</summary>
    public object? NewValue { get; init; }
}

/// <summary>差异类型</summary>
public enum DifferenceType
{
    /// <summary>修改</summary>
    Modified,
    /// <summary>新增</summary>
    Added,
    /// <summary>删除</summary>
    Removed
}
