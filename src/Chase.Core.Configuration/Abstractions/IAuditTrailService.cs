using Chase.Core.Configuration.Models;
using Chase.Core.Result;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>审计追踪服务</summary>
public interface IAuditTrailService
{
    /// <summary>记录审计条目</summary>
    Task<RecordResult> RecordAsync(AuditEntry entry, CancellationToken ct = default);

    /// <summary>按配方查询</summary>
    Task<RecordResult<IReadOnlyList<AuditEntry>>> QueryByRecipeAsync(string recipeId, CancellationToken ct = default);

    /// <summary>按时间范围查询</summary>
    Task<RecordResult<IReadOnlyList<AuditEntry>>> QueryByTimeRangeAsync(DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>按操作员查询</summary>
    Task<RecordResult<IReadOnlyList<AuditEntry>>> QueryByOperatorAsync(string operatorId, CancellationToken ct = default);
}
