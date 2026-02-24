using Chase.Core.Configuration.Models;
using Chase.Core.Result;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>备份服务（双路径备份）</summary>
public interface IBackupService
{
    /// <summary>备份</summary>
    Task<RecordResult> BackupAsync(string sourcePath, CancellationToken ct = default);

    /// <summary>列出备份</summary>
    IReadOnlyList<BackupInfo> ListBackups(string configName);

    /// <summary>恢复</summary>
    Task<RecordResult> RestoreAsync(string backupId, string targetPath, CancellationToken ct = default);

    /// <summary>清理过期备份</summary>
    Task<RecordResult> CleanupAsync(int retainDays = 30, CancellationToken ct = default);
}
