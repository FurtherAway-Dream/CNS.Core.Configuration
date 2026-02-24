using Chase.Core.Configuration.Models;
using Chase.Core.Result;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>配置同步服务</summary>
public interface IConfigSyncService
{
    /// <summary>同步</summary>
    Task<RecordResult<SyncStatus>> SyncAsync(CancellationToken ct = default);

    /// <summary>获取状态</summary>
    SyncStatus GetStatus();

    /// <summary>是否启用</summary>
    bool IsEnabled { get; }
}

/// <summary>同步传输层</summary>
public interface IConfigSyncTransport
{
    /// <summary>推送</summary>
    Task<RecordResult> PushAsync(string filePath, byte[] data, CancellationToken ct = default);

    /// <summary>拉取</summary>
    Task<RecordResult<byte[]>> PullAsync(string filePath, CancellationToken ct = default);
}
