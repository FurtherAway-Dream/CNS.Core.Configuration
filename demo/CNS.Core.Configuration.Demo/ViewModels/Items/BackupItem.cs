using CNS.Core.Configuration.Models;

namespace CNS.Core.Configuration.Demo.ViewModels.Items;

/// <summary>
/// BackupInfo 的 UI 展示包装
/// </summary>
public sealed class BackupItem
{
    /// <summary>备份 ID（文件路径）</summary>
    public string BackupId { get; init; } = string.Empty;

    /// <summary>配置名称</summary>
    public string ConfigName { get; init; } = string.Empty;

    /// <summary>创建时间</summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>备份位置</summary>
    public string Location { get; init; } = string.Empty;

    /// <summary>文件大小（字节）</summary>
    public long FileSize { get; init; }

    /// <summary>从 BackupInfo 创建</summary>
    public static BackupItem FromInfo(BackupInfo info) => new()
    {
        BackupId = info.BackupId,
        ConfigName = info.ConfigName,
        CreatedAt = info.CreatedAt,
        Location = info.Location ?? string.Empty,
        FileSize = info.FileSize,
    };
}
