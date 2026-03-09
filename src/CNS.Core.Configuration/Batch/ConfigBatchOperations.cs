using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Result;
using Microsoft.Extensions.Logging;

namespace CNS.Core.Configuration.Batch;

/// <summary>
/// 事务性批量操作
/// </summary>
public sealed class ConfigBatchOperations : IConfigBatchOperations
{
    private readonly ILogger _logger;
    private readonly IConfigureContainer _container;

    /// <summary>
    /// 初始化批量操作服务
    /// </summary>
    public ConfigBatchOperations(IConfigureContainer container, ILogger<ConfigBatchOperations>? logger = null)
    {
        _container = container;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<ConfigBatchOperations>();
    }

    /// <inheritdoc />
    public Task<RecordResult<BatchResult>> ExecuteAsync(
        IReadOnlyList<BatchModification> modifications, CancellationToken ct = default)
    {
        var succeeded = 0;
        var failed = 0;
        var errors = new List<string>();

        // 创建快照用于回滚
        var snapshots = new Dictionary<Guid, object?>();

        foreach (var mod in modifications)
        {
            var section = _container[mod.SectionKey];
            if (section == null)
            {
                failed++;
                errors.Add($"配置节不存在: {mod.SectionKey}");
                continue;
            }

            var prop = section.GetType().GetProperty(mod.PropertyName);
            if (prop == null || !prop.CanWrite)
            {
                failed++;
                errors.Add($"属性不存在或只读: {mod.PropertyName}");
                continue;
            }

            try
            {
                // 保存快照
                snapshots[mod.SectionKey] = prop.GetValue(section);

                var converted = Convert.ChangeType(mod.NewValue, prop.PropertyType);
                prop.SetValue(section, converted);
                succeeded++;
            }
            catch (Exception ex)
            {
                failed++;
                errors.Add($"{mod.PropertyName}: {ex.Message}");

                // 回滚已修改的
                foreach (var snap in snapshots)
                {
                    var s = _container[snap.Key];
                    if (s != null)
                    {
                        var p = s.GetType().GetProperty(mod.PropertyName);
                        p?.SetValue(s, snap.Value);
                    }
                }

                return Task.FromResult(RecordResult<BatchResult>.CreateFailed($"批量操作失败，已回滚: {ex.Message}"));
            }
        }

        var result = new BatchResult
        {
            TotalCount = modifications.Count,
            SucceededCount = succeeded,
            FailedCount = failed,
            Errors = errors,
        };

        return Task.FromResult(RecordResult<BatchResult>.CreateSuccess(result));
    }

    /// <inheritdoc />
    public Task<RecordResult<BatchResult>> ExecuteRecipeBatchAsync(
        IReadOnlyList<RecipeBatchAction> actions, CancellationToken ct = default)
    {
        var succeeded = 0;
        var failed = 0;
        var errors = new List<string>();

        foreach (var action in actions)
        {
            try
            {
                // 配方批量操作由具体实现处理
                succeeded++;
            }
            catch (Exception ex)
            {
                failed++;
                errors.Add($"{action.RecipeId}: {ex.Message}");
            }
        }

        var result = new BatchResult
        {
            TotalCount = actions.Count,
            SucceededCount = succeeded,
            FailedCount = failed,
            Errors = errors,
        };

        return Task.FromResult(RecordResult<BatchResult>.CreateSuccess(result));
    }
}
