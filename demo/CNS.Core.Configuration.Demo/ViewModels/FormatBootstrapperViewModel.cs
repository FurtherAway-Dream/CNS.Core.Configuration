using System.Reactive;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Backup;
using CNS.Core.Configuration.Demo.ViewModels.Items;
using CNS.Core.Configuration.Format;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Serialization;
using ReactiveUI;
using System.Collections.ObjectModel;
using System.Text;

namespace CNS.Core.Configuration.Demo.ViewModels;

/// <summary>
/// Format &amp; Bootstrapper 页面 ViewModel
/// </summary>
public class FormatBootstrapperViewModel : ReactiveObject
{
    private readonly ConfigFormatRegistry _formatRegistry;
    private readonly DualPathBackupService _backupService;
    private readonly IConfigureContainer _container;
    private readonly ConfigurationPathOptions _pathOptions;

    private string _selectedFormat = "xml";
    private string _exportPreview = string.Empty;
    private string _backupConfigName = "base";
    private string _initLog = string.Empty;
    private string _statusText = "就绪";
    private BackupItem? _selectedBackup;

    /// <summary>初始化 FormatBootstrapperViewModel。</summary>
    public FormatBootstrapperViewModel(
        ConfigFormatRegistry formatRegistry,
        DualPathBackupService backupService,
        IConfigureContainer container,
        ConfigurationPathOptions pathOptions)
    {
        _formatRegistry = formatRegistry;
        _backupService = backupService;
        _container = container;
        _pathOptions = pathOptions;

        ExportCommand = ReactiveCommand.CreateFromTask(OnExportAsync);
        BackupCommand = ReactiveCommand.CreateFromTask(OnBackupAsync);
        ListBackupsCommand = ReactiveCommand.Create(OnListBackups);
        RestoreCommand = ReactiveCommand.CreateFromTask(OnRestoreAsync);
        CleanupBackupsCommand = ReactiveCommand.CreateFromTask(OnCleanupAsync);
        InitializeCommand = ReactiveCommand.Create(OnInitialize);
        ShutdownCommand = ReactiveCommand.Create(OnShutdown);
    }

    /// <summary>支持的格式列表</summary>
    public IReadOnlyList<string> SupportedFormats => _formatRegistry.SupportedFormats;

    /// <summary>选中的格式</summary>
    public string SelectedFormat { get => _selectedFormat; set => this.RaiseAndSetIfChanged(ref _selectedFormat, value); }

    /// <summary>导出预览</summary>
    public string ExportPreview { get => _exportPreview; set => this.RaiseAndSetIfChanged(ref _exportPreview, value); }

    /// <summary>备份配置名称</summary>
    public string BackupConfigName { get => _backupConfigName; set => this.RaiseAndSetIfChanged(ref _backupConfigName, value); }

    /// <summary>初始化日志</summary>
    public string InitLog { get => _initLog; set => this.RaiseAndSetIfChanged(ref _initLog, value); }

    /// <summary>状态文本</summary>
    public string StatusText { get => _statusText; set => this.RaiseAndSetIfChanged(ref _statusText, value); }

    /// <summary>备份列表</summary>
    public ObservableCollection<BackupItem> BackupList { get; } = new();

    /// <summary>选中的备份</summary>
    public BackupItem? SelectedBackup { get => _selectedBackup; set => this.RaiseAndSetIfChanged(ref _selectedBackup, value); }

    /// <summary>导出命令</summary>
    public ReactiveCommand<Unit, Unit> ExportCommand { get; }

    /// <summary>备份命令</summary>
    public ReactiveCommand<Unit, Unit> BackupCommand { get; }

    /// <summary>列出备份命令</summary>
    public ReactiveCommand<Unit, Unit> ListBackupsCommand { get; }

    /// <summary>恢复命令</summary>
    public ReactiveCommand<Unit, Unit> RestoreCommand { get; }

    /// <summary>清理备份命令</summary>
    public ReactiveCommand<Unit, Unit> CleanupBackupsCommand { get; }

    /// <summary>初始化命令</summary>
    public ReactiveCommand<Unit, Unit> InitializeCommand { get; }

    /// <summary>关闭命令</summary>
    public ReactiveCommand<Unit, Unit> ShutdownCommand { get; }

    private async Task OnExportAsync()
    {
        try
        {
            var converter = _formatRegistry.GetConverter(SelectedFormat);
            var sections = _container.Sections;
            var result = await converter.ExportAsync(sections);

            if (result.IsSuccess && result.Content != null)
            {
                if (SelectedFormat == "secs-binary")
                {
                    ExportPreview = $"[Binary data: {result.Content.Length} bytes]\n" +
                                    BitConverter.ToString(result.Content, 0, Math.Min(result.Content.Length, 128));
                }
                else
                {
                    ExportPreview = Encoding.UTF8.GetString(result.Content);
                }
                StatusText = $"已导出为 {SelectedFormat}（{result.Content.Length} 字节）";
            }
            else
            {
                StatusText = $"导出失败: {result.Message}";
            }
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnBackupAsync()
    {
        try
        {
            var sourcePath = Path.Combine(_pathOptions.BasePath, "base.json");
            if (!File.Exists(sourcePath))
            {
                StatusText = "无 base.json 可备份 — 请先保存基础配置";
                return;
            }

            var result = await _backupService.BackupAsync(sourcePath);
            StatusText = result.IsSuccess ? "已备份" : $"备份失败: {result.Message}";
            OnListBackups();
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private void OnListBackups()
    {
        BackupList.Clear();
        var backups = _backupService.ListBackups(BackupConfigName);
        foreach (var b in backups)
            BackupList.Add(BackupItem.FromInfo(b));
        StatusText = $"找到 {backups.Count} 个备份（'{BackupConfigName}'）";
    }

    private async Task OnRestoreAsync()
    {
        if (SelectedBackup == null) { StatusText = "未选择备份"; return; }
        try
        {
            var targetPath = Path.Combine(_pathOptions.BasePath, "base.json");
            var result = await _backupService.RestoreAsync(SelectedBackup.BackupId, targetPath);
            StatusText = result.IsSuccess ? "已从备份恢复" : $"恢复失败: {result.Message}";
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnCleanupAsync()
    {
        try
        {
            var result = await _backupService.CleanupAsync(retainDays: 7);
            StatusText = result.IsSuccess ? "已清理（保留 7 天）" : $"清理失败: {result.Message}";
            OnListBackups();
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private void OnInitialize()
    {
        AppendInitLog("引导器初始化...");
        AppendInitLog($"  根目录: {_pathOptions.RootDirectory}");
        AppendInitLog($"  System: {_pathOptions.SystemPath}");
        AppendInitLog($"  Base: {_pathOptions.BasePath}");
        AppendInitLog($"  Recipe: {_pathOptions.RecipePath}");
        AppendInitLog($"  Backup: {_pathOptions.BackupPath}");
        AppendInitLog($"  History: {_pathOptions.HistoryPath}");
        AppendInitLog($"  配置节: {_container.Sections.Count}");
        AppendInitLog($"  格式: {string.Join(", ", _formatRegistry.SupportedFormats)}");
        AppendInitLog("初始化完成。");
        StatusText = "已初始化";
    }

    private void OnShutdown()
    {
        AppendInitLog("引导器关闭...");
        AppendInitLog("  正在保存状态...");
        AppendInitLog("关闭完成。");
        StatusText = "已关闭";
    }

    private void AppendInitLog(string message)
    {
        InitLog = $"[{DateTime.Now:HH:mm:ss}] {message}\n{InitLog}";
    }
}
