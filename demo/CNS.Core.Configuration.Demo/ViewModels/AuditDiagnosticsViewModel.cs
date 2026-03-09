using System.Reactive;
using CNS.Core.Configuration.Audit;
using CNS.Core.Configuration.Demo.ViewModels.Items;
using CNS.Core.Configuration.Diagnostics;
using CNS.Core.Configuration.Models;
using ReactiveUI;
using System.Collections.ObjectModel;

namespace CNS.Core.Configuration.Demo.ViewModels;

/// <summary>
/// Audit &amp; Diagnostics 页面 ViewModel
/// </summary>
public class AuditDiagnosticsViewModel : ReactiveObject
{
    private readonly FileAuditTrailService _auditTrail;
    private readonly ConfigDiagnostics _diagnostics;

    private string _queryRecipeId = string.Empty;
    private string _queryOperatorId = "DemoUser";
    private string _auditOperatorId = "DemoUser";
    private string _auditAction = "ModifyParameter";
    private string _auditDescription = "Demo audit entry";
    private string _healthReport = string.Empty;
    private string _performanceMetrics = string.Empty;
    private string _recentChanges = string.Empty;
    private string _statusText = "就绪";

    /// <summary>初始化 AuditDiagnosticsViewModel。</summary>
    public AuditDiagnosticsViewModel(
        FileAuditTrailService auditTrail,
        ConfigDiagnostics diagnostics)
    {
        _auditTrail = auditTrail;
        _diagnostics = diagnostics;

        QueryByRecipeCommand = ReactiveCommand.CreateFromTask(OnQueryByRecipeAsync);
        QueryByOperatorCommand = ReactiveCommand.CreateFromTask(OnQueryByOperatorAsync);
        QueryByTimeRangeCommand = ReactiveCommand.CreateFromTask(OnQueryByTimeRangeAsync);
        RecordAuditCommand = ReactiveCommand.CreateFromTask(OnRecordAuditAsync);
        RefreshHealthCommand = ReactiveCommand.Create(OnRefreshHealth);
        RefreshMetricsCommand = ReactiveCommand.Create(OnRefreshMetrics);
        RefreshRecentChangesCommand = ReactiveCommand.Create(OnRefreshRecentChanges);
    }

    /// <summary>查询配方 ID</summary>
    public string QueryRecipeId { get => _queryRecipeId; set => this.RaiseAndSetIfChanged(ref _queryRecipeId, value); }

    /// <summary>查询操作员 ID</summary>
    public string QueryOperatorId { get => _queryOperatorId; set => this.RaiseAndSetIfChanged(ref _queryOperatorId, value); }

    /// <summary>审计操作员 ID</summary>
    public string AuditOperatorId { get => _auditOperatorId; set => this.RaiseAndSetIfChanged(ref _auditOperatorId, value); }

    /// <summary>审计操作类型</summary>
    public string AuditAction { get => _auditAction; set => this.RaiseAndSetIfChanged(ref _auditAction, value); }

    /// <summary>审计描述</summary>
    public string AuditDescription { get => _auditDescription; set => this.RaiseAndSetIfChanged(ref _auditDescription, value); }

    /// <summary>健康报告</summary>
    public string HealthReport { get => _healthReport; set => this.RaiseAndSetIfChanged(ref _healthReport, value); }

    /// <summary>性能指标</summary>
    public string PerformanceMetrics { get => _performanceMetrics; set => this.RaiseAndSetIfChanged(ref _performanceMetrics, value); }

    /// <summary>最近变更</summary>
    public string RecentChanges { get => _recentChanges; set => this.RaiseAndSetIfChanged(ref _recentChanges, value); }

    /// <summary>状态文本</summary>
    public string StatusText { get => _statusText; set => this.RaiseAndSetIfChanged(ref _statusText, value); }

    /// <summary>审计条目列表</summary>
    public ObservableCollection<AuditEntryItem> AuditEntries { get; } = new();

    /// <summary>按配方查询命令</summary>
    public ReactiveCommand<Unit, Unit> QueryByRecipeCommand { get; }

    /// <summary>按操作员查询命令</summary>
    public ReactiveCommand<Unit, Unit> QueryByOperatorCommand { get; }

    /// <summary>按时间范围查询命令</summary>
    public ReactiveCommand<Unit, Unit> QueryByTimeRangeCommand { get; }

    /// <summary>记录审计条目命令</summary>
    public ReactiveCommand<Unit, Unit> RecordAuditCommand { get; }

    /// <summary>刷新健康报告命令</summary>
    public ReactiveCommand<Unit, Unit> RefreshHealthCommand { get; }

    /// <summary>刷新性能指标命令</summary>
    public ReactiveCommand<Unit, Unit> RefreshMetricsCommand { get; }

    /// <summary>刷新最近变更命令</summary>
    public ReactiveCommand<Unit, Unit> RefreshRecentChangesCommand { get; }

    private async Task OnQueryByRecipeAsync()
    {
        try
        {
            var result = await _auditTrail.QueryByRecipeAsync(QueryRecipeId);
            LoadAuditEntries(result.IsSuccess ? result.Content! : Array.Empty<AuditEntry>());
            StatusText = result.IsSuccess ? $"找到 {AuditEntries.Count} 条记录" : $"查询失败: {result.Message}";
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnQueryByOperatorAsync()
    {
        try
        {
            var result = await _auditTrail.QueryByOperatorAsync(QueryOperatorId);
            LoadAuditEntries(result.IsSuccess ? result.Content! : Array.Empty<AuditEntry>());
            StatusText = result.IsSuccess ? $"找到 {AuditEntries.Count} 条记录" : $"查询失败: {result.Message}";
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnQueryByTimeRangeAsync()
    {
        try
        {
            var from = DateTime.UtcNow.AddDays(-7);
            var to = DateTime.UtcNow;
            var result = await _auditTrail.QueryByTimeRangeAsync(from, to);
            LoadAuditEntries(result.IsSuccess ? result.Content! : Array.Empty<AuditEntry>());
            StatusText = result.IsSuccess ? $"找到 {AuditEntries.Count} 条记录（最近 7 天）" : $"查询失败: {result.Message}";
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnRecordAuditAsync()
    {
        try
        {
            var entry = new AuditEntry
            {
                OperatorId = AuditOperatorId,
                Action = AuditAction,
                Tier = ConfigurationTier.Recipe,
                Description = AuditDescription,
            };
            var result = await _auditTrail.RecordAsync(entry);
            StatusText = result.IsSuccess ? "审计条目已记录" : $"记录失败: {result.Message}";
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private void OnRefreshHealth()
    {
        var report = _diagnostics.GetHealthReport();
        HealthReport = $"健康: {report.IsHealthy}\n" +
                       $"总配置节: {report.TotalSections}\n" +
                       $"无效: {report.InvalidSections}\n" +
                       $"脏数据: {report.DirtySections}\n" +
                       $"运行时间: {report.Uptime.ToString(@"hh\:mm\:ss")}";
        StatusText = "健康报告已刷新";
    }

    private void OnRefreshMetrics()
    {
        var metrics = _diagnostics.GetPerformanceMetrics();
        PerformanceMetrics = $"加载次数: {metrics.LoadCount}\n" +
                             $"保存次数: {metrics.SaveCount}\n" +
                             $"运行时间: {metrics.Uptime.ToString(@"hh\:mm\:ss")}";
        StatusText = "性能指标已刷新";
    }

    private void OnRefreshRecentChanges()
    {
        var changes = _diagnostics.GetRecentChanges();
        if (changes.Count == 0)
        {
            RecentChanges = "（无最近变更）";
        }
        else
        {
            var lines = changes.Select(c => $"[{c.DiffType}] {c.SectionName}.{c.PropertyPath}: {c.OldValue} -> {c.NewValue}");
            RecentChanges = string.Join("\n", lines);
        }
        StatusText = $"最近变更: {changes.Count} 条";
    }

    private void LoadAuditEntries(IReadOnlyList<AuditEntry> entries)
    {
        AuditEntries.Clear();
        foreach (var entry in entries)
            AuditEntries.Add(AuditEntryItem.FromEntry(entry));
    }
}
