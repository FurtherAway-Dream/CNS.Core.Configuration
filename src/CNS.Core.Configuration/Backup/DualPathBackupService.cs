using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Result;
using Microsoft.Extensions.Logging;

namespace CNS.Core.Configuration.Backup;

/// <summary>
/// 双路径备份服务（本地 + AppData）
/// </summary>
public sealed class DualPathBackupService : IBackupService
{
    private readonly ILogger _logger;
    private readonly string _localBackupPath;
    private readonly string _appDataBackupPath;

    /// <summary>
    /// 初始化双路径备份服务
    /// </summary>
    public DualPathBackupService(string localBackupPath, ILogger<DualPathBackupService>? logger = null)
    {
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<DualPathBackupService>();
        _localBackupPath = localBackupPath;
        _appDataBackupPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CNS", "backup");
    }

    /// <inheritdoc />
    public async Task<RecordResult> BackupAsync(string sourcePath, CancellationToken ct = default)
    {
        try
        {
            if (!File.Exists(sourcePath))
                return RecordResult.CreateFailed($"源文件不存在: {sourcePath}");

            var configName = Path.GetFileNameWithoutExtension(sourcePath);
            var now = DateTime.Now;
            var dateFolder = now.ToString("yyyyMMdd");
            var timestamp = now.ToString("HHmmss");
            var backupFileName = $"{configName}_{timestamp}{Path.GetExtension(sourcePath)}";

            // 本地备份
            var localDir = Path.Combine(_localBackupPath, dateFolder, configName);
            await CopyToBackupAsync(sourcePath, localDir, backupFileName, ct).ConfigureAwait(false);

            // AppData 备份
            var appDataDir = Path.Combine(_appDataBackupPath, dateFolder, configName);
            await CopyToBackupAsync(sourcePath, appDataDir, backupFileName, ct).ConfigureAwait(false);

            _logger.LogInformation("备份完成: {Source} → {Local} + {AppData}", sourcePath, localDir, appDataDir);
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "备份失败: {Source}", sourcePath);
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<BackupInfo> ListBackups(string configName)
    {
        var backups = new List<BackupInfo>();
        CollectBackups(_localBackupPath, configName, "Local", backups);
        CollectBackups(_appDataBackupPath, configName, "AppData", backups);
        return backups.OrderByDescending(b => b.CreatedAt).ToList();
    }

    /// <inheritdoc />
    public Task<RecordResult> RestoreAsync(string backupId, string targetPath, CancellationToken ct = default)
    {
        try
        {
            if (!File.Exists(backupId))
                return Task.FromResult(RecordResult.CreateFailed($"备份文件不存在: {backupId}"));

            var dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.Copy(backupId, targetPath, overwrite: true);
            _logger.LogInformation("恢复完成: {Backup} → {Target}", backupId, targetPath);
            return Task.FromResult(RecordResult.CreateSuccess());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "恢复失败: {BackupId}", backupId);
            return Task.FromResult(RecordResult.CreateFailed(ex.Message));
        }
    }

    /// <inheritdoc />
    public Task<RecordResult> CleanupAsync(int retainDays = 30, CancellationToken ct = default)
    {
        try
        {
            var cutoff = DateTime.Now.AddDays(-retainDays);
            CleanupPath(_localBackupPath, cutoff);
            CleanupPath(_appDataBackupPath, cutoff);
            _logger.LogInformation("备份清理完成，保留 {Days} 天", retainDays);
            return Task.FromResult(RecordResult.CreateSuccess());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "备份清理失败");
            return Task.FromResult(RecordResult.CreateFailed(ex.Message));
        }
    }

    private static async Task CopyToBackupAsync(string source, string dir, string fileName, CancellationToken ct)
    {
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        var dest = Path.Combine(dir, fileName);
        var sourceBytes = await FileHelper.ReadAllBytesAsync(source, ct).ConfigureAwait(false);
        await FileHelper.WriteAllBytesAsync(dest, sourceBytes, ct).ConfigureAwait(false);
    }

    private static void CollectBackups(string basePath, string configName, string location, List<BackupInfo> backups)
    {
        if (!Directory.Exists(basePath)) return;

        foreach (var dateDir in Directory.GetDirectories(basePath))
        {
            var configDir = Path.Combine(dateDir, configName);
            if (!Directory.Exists(configDir)) continue;

            foreach (var file in Directory.GetFiles(configDir))
            {
                backups.Add(new BackupInfo
                {
                    BackupId = file,
                    ConfigName = configName,
                    FilePath = file,
                    CreatedAt = File.GetCreationTimeUtc(file),
                    FileSize = new FileInfo(file).Length,
                    Location = location,
                });
            }
        }
    }

    private static void CleanupPath(string basePath, DateTime cutoff)
    {
        if (!Directory.Exists(basePath)) return;

        foreach (var dateDir in Directory.GetDirectories(basePath))
        {
            var dirName = Path.GetFileName(dateDir);
            if (DateTime.TryParseExact(dirName, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out var date))
            {
                if (date < cutoff)
                {
                    Directory.Delete(dateDir, recursive: true);
                }
            }
        }
    }
}
