using CNS.Core.Configuration.Models;

namespace CNS.Core.Configuration.Demo.ViewModels.Items;

/// <summary>
/// ConfigSnapshot 的 UI 展示包装
/// </summary>
public sealed class SnapshotItem
{
    /// <summary>快照 ID</summary>
    public Guid Id { get; init; }

    /// <summary>标签</summary>
    public string Label { get; init; } = string.Empty;

    /// <summary>创建时间</summary>
    public DateTime Timestamp { get; init; }

    /// <summary>配置节数量</summary>
    public int SectionCount { get; init; }

    /// <summary>从 ConfigSnapshot 创建</summary>
    public static SnapshotItem FromSnapshot(ConfigSnapshot snapshot) => new()
    {
        Id = snapshot.Id,
        Label = snapshot.Label,
        Timestamp = snapshot.Timestamp,
        SectionCount = snapshot.Sections.Count,
    };
}
