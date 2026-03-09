using System.Text.Json;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Result;
using Microsoft.Extensions.Logging;

namespace CNS.Core.Configuration.Audit;

/// <summary>
/// 基于文件的审计追踪服务（append-only JSON）
/// </summary>
public sealed class FileAuditTrailService : IAuditTrailService
{
    private readonly ILogger _logger;
    private static readonly JsonSerializerOptions s_jsonOptions = new() { WriteIndented = false };
    private readonly string _historyPath;
    private readonly object _lock = new();

    /// <summary>
    /// 初始化审计服务
    /// </summary>
    /// <param name="historyPath">审计日志目录</param>
    /// <param name="logger">日志记录器（可选）</param>
    public FileAuditTrailService(string historyPath, ILogger<FileAuditTrailService>? logger = null)
    {
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<FileAuditTrailService>();
        _historyPath = historyPath;
        if (!Directory.Exists(_historyPath))
            Directory.CreateDirectory(_historyPath);
    }

    /// <inheritdoc />
    public Task<RecordResult> RecordAsync(AuditEntry entry, CancellationToken ct = default)
    {
        try
        {
            var fileName = $"audit_{DateTime.UtcNow:yyyyMMdd}.jsonl";
            var filePath = Path.Combine(_historyPath, fileName);
            var json = JsonSerializer.Serialize(entry, s_jsonOptions);

            lock (_lock)
            {
                File.AppendAllText(filePath, json + Environment.NewLine);
            }

            _logger.LogDebug("审计记录: {Action} by {Operator}", entry.Action, entry.OperatorId);
            return Task.FromResult(RecordResult.CreateSuccess());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "审计记录失败");
            return Task.FromResult(RecordResult.CreateFailed(ex.Message));
        }
    }

    /// <inheritdoc />
    public async Task<RecordResult<IReadOnlyList<AuditEntry>>> QueryByRecipeAsync(
        string recipeId, CancellationToken ct = default)
    {
        var entries = await LoadAllEntriesAsync(ct).ConfigureAwait(false);
        var filtered = entries.Where(e => e.RecipeId == recipeId).ToList();
        return RecordResult<IReadOnlyList<AuditEntry>>.CreateSuccess(filtered);
    }

    /// <inheritdoc />
    public async Task<RecordResult<IReadOnlyList<AuditEntry>>> QueryByTimeRangeAsync(
        DateTime from, DateTime to, CancellationToken ct = default)
    {
        var entries = await LoadAllEntriesAsync(ct).ConfigureAwait(false);
        var filtered = entries.Where(e => e.Timestamp >= from && e.Timestamp <= to).ToList();
        return RecordResult<IReadOnlyList<AuditEntry>>.CreateSuccess(filtered);
    }

    /// <inheritdoc />
    public async Task<RecordResult<IReadOnlyList<AuditEntry>>> QueryByOperatorAsync(
        string operatorId, CancellationToken ct = default)
    {
        var entries = await LoadAllEntriesAsync(ct).ConfigureAwait(false);
        var filtered = entries.Where(e => e.OperatorId == operatorId).ToList();
        return RecordResult<IReadOnlyList<AuditEntry>>.CreateSuccess(filtered);
    }

    private async Task<List<AuditEntry>> LoadAllEntriesAsync(CancellationToken ct)
    {
        var entries = new List<AuditEntry>();
        if (!Directory.Exists(_historyPath)) return entries;

        foreach (var file in Directory.GetFiles(_historyPath, "audit_*.jsonl"))
        {
            var lines = await FileHelper.ReadAllLinesAsync(file, ct).ConfigureAwait(false);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    var entry = JsonSerializer.Deserialize<AuditEntry>(line, s_jsonOptions);
                    if (entry != null) entries.Add(entry);
                }
                catch { /* 跳过损坏行 */ }
            }
        }

        return entries;
    }
}
