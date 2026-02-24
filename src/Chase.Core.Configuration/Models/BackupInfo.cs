namespace Chase.Core.Configuration.Models;

/// <summary>备份信息</summary>
public sealed class BackupInfo
{
    /// <summary>备份 ID</summary>
    public required string BackupId { get; init; }

    /// <summary>配置名称</summary>
    public required string ConfigName { get; init; }

    /// <summary>备份时间 (UTC)</summary>
    public DateTime Timestamp { get; init; }

    /// <summary>创建时间 (UTC)</summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>文件路径</summary>
    public required string FilePath { get; init; }

    /// <summary>备份位置</summary>
    public string? Location { get; init; }

    /// <summary>文件大小（字节）</summary>
    public long FileSize { get; init; }
}
