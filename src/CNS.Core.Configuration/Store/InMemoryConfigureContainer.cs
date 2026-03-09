using System.Collections.Concurrent;
using CNS.Core.Configuration.Abstractions;

namespace CNS.Core.Configuration.Store;

/// <summary>
/// 纯内存配置容器 — 线程安全，支持递归 Flatten、同 Key 覆盖
/// </summary>
public sealed class InMemoryConfigureContainer : IConfigureContainer
{
    private readonly List<IConfigure> _sections = new();
    private readonly ConcurrentDictionary<Type, List<IConfigure>> _typeCache = new();
    private readonly object _lock = new();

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
    public void Register(IConfigure section)
    {
        if (section is null) throw new ArgumentNullException(nameof(section));
        lock (_lock)
        {
            _sections.RemoveAll(s => s.Key == section.Key);
            _sections.Add(section);
        }
        InvalidateCache();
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
                return FlattenInternal().Where(s => s is T).ToList();
            }
        });
        return cached.Cast<T>().ToList();
    }

    /// <inheritdoc />
    public IReadOnlyList<IConfigure> Flatten()
    {
        lock (_lock)
        {
            return FlattenInternal();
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

    private List<IConfigure> FlattenInternal()
    {
        var result = new List<IConfigure>();
        foreach (var section in _sections)
        {
            result.Add(section);
            if (section is ICompositeConfigure composite)
            {
                FlattenRecursive(composite.GetItems(), result);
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
}
