using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Text.Json.Serialization;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Models.Attributes;
using Chase.Core.Identity;

namespace Chase.Core.Configuration.Base;

/// <summary>
/// 组合配置基类 — Children 模式
/// <para>内部持有 List&lt;T&gt; 子项集合，实现 ICompositeConfigure + IEnumerable&lt;T&gt;</para>
/// </summary>
/// <typeparam name="T">子项类型，必须实现 IConfigure</typeparam>
public abstract class CompositeConfigureBase<T> : ConfigureBase, ICompositeConfigure, IEnumerable<T>, IDisposable
    where T : class, IConfigure
{
    private readonly List<T> _children = new();
    private bool _disposed;

    /// <summary>子项类型</summary>
    [JsonIgnore]
    [ConfigureIgnore]
    [Browsable(false)]
    public Type ItemType => typeof(T);

    /// <summary>子项集合（只读视图）</summary>
    [ConfigureItems]
    [Browsable(false)]
    public IReadOnlyList<T> Children => _children;

    /// <summary>子项数量</summary>
    [JsonIgnore]
    [ConfigureIgnore]
    [Browsable(false)]
    public int ChildCount => _children.Count;

    /// <summary>获取所有子项</summary>
    public IReadOnlyList<IConfigure> GetItems() => _children.Cast<IConfigure>().ToList();

    /// <summary>添加子项</summary>
    public void AddItem(IConfigure item)
    {
        if (item is T typed)
        {
            _children.Add(typed);
            MarkDirty();
        }
        else
        {
            throw new ArgumentException($"期望类型 {typeof(T).Name}，实际类型 {item.GetType().Name}", nameof(item));
        }
    }

    /// <summary>添加强类型子项</summary>
    public void Add(T item)
    {
        _children.Add(item);
        MarkDirty();
    }

    /// <summary>移除子项</summary>
    public bool RemoveItem(IConfigure item)
    {
        if (item is T typed && _children.Remove(typed))
        {
            MarkDirty();
            return true;
        }
        return false;
    }

    /// <summary>清除所有子项</summary>
    public void ClearItems()
    {
        if (_children.Count > 0)
        {
            _children.Clear();
            MarkDirty();
        }
    }

    /// <summary>按索引获取子项</summary>
    public T this[int index] => _children[index];

    /// <summary>按 Key 查找子项</summary>
    public T? FindByKey(Guid key)
    {
        foreach (var child in _children)
        {
            if (child.Key == key) return child;
            if (child is ICompositeConfigure composite)
            {
                var items = composite.GetItems();
                foreach (var item in items)
                {
                    if (item.Key == key && item is T found) return found;
                }
            }
        }
        return null;
    }

    /// <summary>递归展平所有子项</summary>
    public IReadOnlyList<IConfigure> Flatten()
    {
        var result = new List<IConfigure>();
        FlattenRecursive(_children, result);
        return result;
    }

    private static void FlattenRecursive(IEnumerable<IConfigure> items, List<IConfigure> result)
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
    protected override void OnRestoreDefault(object? param)
    {
        foreach (var child in _children)
        {
            child.RestoreDefault(param);
        }
    }

    /// <inheritdoc />
    protected override void ValidateCore(List<ValidationResult> results)
    {
        foreach (var child in _children)
        {
            if (child is ISelfValidatable validatable)
            {
                var childResults = validatable.Validate();
                results.AddRange(childResults);
            }
        }
    }

    /// <summary>获取枚举器</summary>
    public IEnumerator<T> GetEnumerator() => _children.GetEnumerator();

    /// <summary>获取枚举器</summary>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>释放资源</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>释放资源</summary>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;
        if (disposing)
        {
            foreach (var child in _children)
            {
                if (child is IDisposable disposable)
                    disposable.Dispose();
            }
            _children.Clear();
        }
        _disposed = true;
    }
}
