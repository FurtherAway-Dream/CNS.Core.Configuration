using System.Collections.Concurrent;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Serialization;
using Chase.Core.Result;
using Microsoft.Extensions.Logging;

namespace Chase.Core.Configuration.Store;

/// <summary>
/// 配置存储抽象基类 — Base 和 Recipe 共享
/// </summary>
public abstract class ConfigurationStoreBase : IConfigurationStore
{
    private readonly ILogger _logger;
    private readonly List<IConfigure> _sections = new();
    private readonly ConcurrentDictionary<Type, List<IConfigure>> _typeCache = new();
    private readonly object _lock = new();

    /// <summary>序列化器</summary>
    protected IConfigureSerializer Serializer { get; }

    /// <inheritdoc />
    public string FilePath { get; }

    /// <inheritdoc />
    public abstract ConfigurationTier Tier { get; }

    /// <summary>
    /// 初始化存储基类
    /// </summary>
    protected ConfigurationStoreBase(string filePath, IConfigureSerializer serializer, ILogger? logger = null)
    {
        FilePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        Serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger(GetType());
    }

    /// <inheritdoc />
    public IReadOnlyList<IConfigure> Sections
    {
        get
        {
            lock (_lock) return _sections.ToList();
        }
    }

    /// <inheritdoc />
    public IConfigure? this[Guid key]
    {
        get
        {
            lock (_lock) return _sections.FirstOrDefault(s => s.Key == key);
        }
    }

    /// <inheritdoc />
    public T? Get<T>(int index = 0) where T : class, IConfigure
    {
        var all = GetAll<T>();
        return index < all.Count ? all[index] : null;
    }

    /// <inheritdoc />
    public IReadOnlyList<T> GetAll<T>() where T : class, IConfigure
    {
        var cached = _typeCache.GetOrAdd(typeof(T), _ =>
        {
            lock (_lock)
            {
                return _sections.Where(s => s is T).ToList();
            }
        });
        return cached.Cast<T>().ToList();
    }

    /// <inheritdoc />
    public IReadOnlyList<IConfigure> Flatten()
    {
        var result = new List<IConfigure>();
        lock (_lock)
        {
            foreach (var section in _sections)
            {
                result.Add(section);
                if (section is ICompositeConfigure composite)
                {
                    FlattenRecursive(composite.GetItems(), result);
                }
            }
        }
        return result;
    }

    private static void FlattenRecursive(IReadOnlyList<IConfigure> items, List<IConfigure> result)
    {
        foreach (var item in items)
        {
            result.Add(item);
            if (item is ICompositeConfigure composite)
            {
                FlattenRecursive(composite.GetItems(), result);
            }
        }
    }

    /// <inheritdoc />
    public bool TryGet<T>(out T? result, int index = 0) where T : class, IConfigure
    {
        result = Get<T>(index);
        return result != null;
    }

    /// <inheritdoc />
    public bool Contains(Guid key)
    {
        lock (_lock) return _sections.Any(s => s.Key == key);
    }

    /// <inheritdoc />
    public void Register(IConfigure section)
    {
        lock (_lock)
        {
            // 移除同 Key 的旧节
            _sections.RemoveAll(s => s.Key == section.Key);
            _sections.Add(section);
        }
        InvalidateCache();
        _logger.LogDebug("注册配置节: {Name} [{Key}]", section.Name, section.Key);
    }

    /// <inheritdoc />
    public bool Remove(Guid key)
    {
        bool removed;
        lock (_lock)
        {
            removed = _sections.RemoveAll(s => s.Key == key) > 0;
        }
        if (removed) InvalidateCache();
        return removed;
    }

    /// <inheritdoc />
    public void InvalidateCache() => _typeCache.Clear();

    /// <inheritdoc />
    public virtual async Task<RecordResult> SaveAsync(CancellationToken ct = default)
    {
        try
        {
            IReadOnlyList<IConfigure> snapshot;
            lock (_lock) { snapshot = _sections.ToList(); }

            var result = await Serializer.SerializeAllAsync(FilePath, snapshot, ct).ConfigureAwait(false);
            if (!result.IsSuccess)
                return RecordResult.CreateFailed(result.Message);

            _logger.LogInformation("保存配置: {FilePath}, {Count} 个配置节", FilePath, snapshot.Count);
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存配置失败: {FilePath}", FilePath);
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public virtual async Task<RecordResult> LoadAsync(CancellationToken ct = default)
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                _logger.LogWarning("配置文件不存在，使用默认值: {FilePath}", FilePath);
                return RecordResult.CreateSuccess();
            }

            var result = await Serializer.DeserializeAllAsync(FilePath, ct).ConfigureAwait(false);
            if (!result.IsSuccess)
                return RecordResult.CreateFailed(result.Message);

            var report = result.Content!;
            lock (_lock)
            {
                foreach (var section in report.Sections)
                {
                    var existing = _sections.FirstOrDefault(s => s.Key == section.Key);
                    if (existing != null)
                    {
                        // 已注册的节：属性映射（保持指针不变）
                        Base.ConfigureCloner.CopyProperties(section, existing);
                    }
                    else
                    {
                        _sections.Add(section);
                    }
                }
            }
            InvalidateCache();

            _logger.LogInformation("加载配置: {FilePath}, {Count} 个配置节", FilePath, report.Sections.Count);
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载配置失败: {FilePath}", FilePath);
            return RecordResult.CreateFailed(ex.Message);
        }
    }
}
