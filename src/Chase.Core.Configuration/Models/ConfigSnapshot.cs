using Chase.Core.Configuration.Abstractions;

namespace Chase.Core.Configuration.Models;

/// <summary>配置快照</summary>
public sealed class ConfigSnapshot
{
    /// <summary>快照 ID</summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>标签</summary>
    public string Label { get; set; } = "";

    /// <summary>创建时间 (UTC)</summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>快照中的配置节集合</summary>
    public IReadOnlyList<IConfigure> Sections { get; set; } = Array.Empty<IConfigure>();
}
