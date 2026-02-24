namespace Chase.Core.Configuration.Models;

/// <summary>同步状态</summary>
public sealed class SyncStatus
{
    /// <summary>最后同步时间 (UTC)</summary>
    public DateTime? LastSyncTime { get; init; }

    /// <summary>是否同步中</summary>
    public bool IsSyncing { get; init; }

    /// <summary>最后错误</summary>
    public string? LastError { get; init; }

    /// <summary>同步状态</summary>
    public SyncState State { get; init; }

    /// <summary>同步消息</summary>
    public string? Message { get; init; }
}

/// <summary>同步状态枚举</summary>
public enum SyncState { Idle, Syncing, Success, Failed, Error, Disabled }
