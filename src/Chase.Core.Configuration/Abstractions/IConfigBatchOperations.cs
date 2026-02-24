using Chase.Core.Configuration.Models;
using Chase.Core.Result;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>批量操作</summary>
public interface IConfigBatchOperations
{
    /// <summary>执行批量修改</summary>
    Task<RecordResult<BatchResult>> ExecuteAsync(IReadOnlyList<BatchModification> modifications, CancellationToken ct = default);

    /// <summary>执行配方批量操作</summary>
    Task<RecordResult<BatchResult>> ExecuteRecipeBatchAsync(IReadOnlyList<RecipeBatchAction> actions, CancellationToken ct = default);
}
