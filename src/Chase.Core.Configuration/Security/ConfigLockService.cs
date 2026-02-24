using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Models.Exceptions;

namespace Chase.Core.Configuration.Security;

/// <summary>
/// 配置锁定服务
/// </summary>
public sealed class ConfigLockService : IConfigLockService
{
    private readonly Dictionary<ConfigurationTier, LockInfo> _locks = new();
    private readonly object _lock = new();

    /// <inheritdoc />
    public IDisposable Lock(ConfigurationTier tier, string reason)
    {
        lock (_lock)
        {
            if (_locks.ContainsKey(tier))
                throw new ConfigLockedException($"{tier} 级配置已被锁定");

            var info = new LockInfo
            {
                Tier = tier,
                Reason = reason,
                LockedAt = DateTime.UtcNow,
            };
            _locks[tier] = info;
            return new LockHandle(this, tier);
        }
    }

    /// <inheritdoc />
    public bool IsLocked(ConfigurationTier tier)
    {
        lock (_lock) return _locks.ContainsKey(tier);
    }

    /// <inheritdoc />
    public LockInfo? GetLockInfo(ConfigurationTier tier)
    {
        lock (_lock) return _locks.TryGetValue(tier, out var info) ? info : null;
    }

    /// <summary>确保未锁定，否则抛异常</summary>
    public void EnsureNotLocked(ConfigurationTier tier)
    {
        if (IsLocked(tier))
        {
            var info = GetLockInfo(tier);
            throw new ConfigLockedException(
                $"{tier} 级配置已锁定: {info?.Reason}");
        }
    }

    private void Unlock(ConfigurationTier tier)
    {
        lock (_lock) _locks.Remove(tier);
    }

    private sealed class LockHandle : IDisposable
    {
        private readonly ConfigLockService _service;
        private readonly ConfigurationTier _tier;
        private bool _disposed;

        public LockHandle(ConfigLockService service, ConfigurationTier tier)
        {
            _service = service;
            _tier = tier;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _service.Unlock(_tier);
        }
    }
}
