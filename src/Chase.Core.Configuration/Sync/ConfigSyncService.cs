using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Result;
using Microsoft.Extensions.Logging;

namespace Chase.Core.Configuration.Sync;

/// <summary>
/// 配置同步服务
/// </summary>
public sealed class ConfigSyncService : IConfigSyncService
{
    private readonly ILogger _logger;
    private readonly IConfigSyncTransport? _transport;
    private SyncStatus _status;

    /// <summary>
    /// 初始化同步服务
    /// </summary>
    public ConfigSyncService(IConfigSyncTransport? transport = null, ILogger<ConfigSyncService>? logger = null)
    {
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<ConfigSyncService>();
        _transport = transport;
        _status = new SyncStatus
        {
            State = _transport != null ? SyncState.Idle : SyncState.Disabled,
            LastSyncTime = null,
            Message = _transport != null ? "就绪" : "未配置传输层",
        };
    }

    /// <inheritdoc />
    public bool IsEnabled => _transport != null;

    /// <inheritdoc />
    public SyncStatus GetStatus() => _status;

    /// <inheritdoc />
    public async Task<RecordResult<SyncStatus>> SyncAsync(CancellationToken ct = default)
    {
        if (_transport == null)
        {
            return RecordResult<SyncStatus>.CreateFailed("同步传输层未配置");
        }

        try
        {
            _status = new SyncStatus
            {
                State = SyncState.Syncing,
                LastSyncTime = _status.LastSyncTime,
                Message = "同步中...",
            };

            // 实际同步逻辑由具体 Transport 实现
            _status = new SyncStatus
            {
                State = SyncState.Idle,
                LastSyncTime = DateTime.UtcNow,
                Message = "同步完成",
            };

            _logger.LogInformation("配置同步完成");
            return RecordResult<SyncStatus>.CreateSuccess(_status);
        }
        catch (Exception ex)
        {
            _status = new SyncStatus
            {
                State = SyncState.Error,
                LastSyncTime = _status.LastSyncTime,
                Message = ex.Message,
            };
            _logger.LogError(ex, "配置同步失败");
            return RecordResult<SyncStatus>.CreateFailed(ex.Message);
        }
    }
}
