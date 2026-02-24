namespace Chase.Core.Configuration.Models;

/// <summary>锁定信息</summary>
public sealed class LockInfo
{
    /// <summary>锁定层级</summary>
    public required ConfigurationTier Tier { get; init; }

    /// <summary>锁定原因</summary>
    public required string Reason { get; init; }

    /// <summary>锁定时间 (UTC)</summary>
    public DateTime LockedAt { get; init; } = DateTime.UtcNow;

    /// <summary>锁定者</summary>
    public string? LockedBy { get; init; }
}
