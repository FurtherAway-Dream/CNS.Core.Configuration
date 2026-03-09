using System.ComponentModel;
using System.Reflection;
using System.Text.Json.Serialization;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Identity;

namespace CNS.Core.Configuration.Base;

/// <summary>
/// 列表配置基类 — 继承 List&lt;T&gt;
/// <para>天然支持 List 操作，同时实现 IConfigure + ICompositeConfigure</para>
/// </summary>
/// <typeparam name="T">子项类型，必须实现 IConfigure</typeparam>
public abstract class ListConfigureBase<T> : List<T>, IConfigure, ICompositeConfigure, ISelfValidatable, IDisposable
    where T : class, IConfigure
{
    private Guid _key;
    private string _name;
    private string _version = "1.0";
    private bool _isDirty;
    private bool _disposed;

    /// <summary>
    /// 初始化列表配置基类
    /// </summary>
    protected ListConfigureBase()
    {
        _name = GetType().Name;
    }

    /// <summary>唯一键（懒生成）</summary>
    [Browsable(false)]
    public Guid Key
    {
        get
        {
            if (_key == Guid.Empty)
                _key = CreateKeyIdentity();
            return _key;
        }
        set => _key = value;
    }

    /// <summary>
    /// 生成 Key 的标识字符串（子类可重写以实现同类型多实例唯一标识）
    /// <para>默认返回 <c>GetType().FullName</c>，同类型所有实例共享同一 Key</para>
    /// </summary>
    protected virtual Guid CreateKeyIdentity() => IdentityGenerator.Create(GetType().FullName ?? GetType().Name);

    /// <summary>
    /// 重置 Key 缓存，下次访问 <see cref="Key"/> 时将重新调用 <see cref="CreateKeyIdentity"/>
    /// <para>子类应在影响 Key 标识的属性 setter 中调用此方法</para>
    /// </summary>
    protected void InvalidateKey() => _key = Guid.Empty;

    /// <summary>名称</summary>
    public string Name
    {
        get => _name;
        set
        {
            if (_name != value)
            {
                _name = value;
                _isDirty = true;
            }
        }
    }

    /// <summary>版本号</summary>
    public string Version
    {
        get => _version;
        set => _version = value;
    }

    /// <summary>脏标记</summary>
    [JsonIgnore]
    [ConfigureIgnore]
    [Browsable(false)]
    public bool IsDirty
    {
        get => _isDirty;
        protected set => _isDirty = value;
    }

    /// <summary>标记为脏</summary>
    protected void MarkDirty() => _isDirty = true;

    /// <summary>清除脏标记</summary>
    public void ClearDirty() => _isDirty = false;

    /// <summary>子项类型</summary>
    [JsonIgnore]
    [ConfigureIgnore]
    [Browsable(false)]
    public Type ItemType => typeof(T);

    /// <summary>获取所有子项</summary>
    public IReadOnlyList<IConfigure> GetItems() => this.Cast<IConfigure>().ToList();

    /// <summary>添加子项</summary>
    public void AddItem(IConfigure item)
    {
        if (item is T typed)
        {
            Add(typed);
            MarkDirty();
        }
        else
        {
            throw new ArgumentException($"期望类型 {typeof(T).Name}，实际类型 {item.GetType().Name}", nameof(item));
        }
    }

    /// <summary>移除子项</summary>
    public bool RemoveItem(IConfigure item)
    {
        if (item is T typed && Remove(typed))
        {
            MarkDirty();
            return true;
        }
        return false;
    }

    /// <summary>清除所有子项</summary>
    public void ClearItems()
    {
        if (Count > 0)
        {
            Clear();
            MarkDirty();
        }
    }

    /// <summary>按 Key 查找子项</summary>
    public T? FindByKey(Guid key)
    {
        foreach (var child in this)
        {
            if (child.Key == key) return child;
            if (child is ICompositeConfigure composite)
            {
                foreach (var item in composite.GetItems())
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
        FlattenRecursive(this, result);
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

    /// <summary>恢复默认值</summary>
    public void RestoreDefault(object? param = null)
    {
        foreach (var child in this)
        {
            child.RestoreDefault(param);
        }
        ClearDirty();
    }

    /// <summary>执行验证</summary>
    public IReadOnlyList<ValidationResult> Validate()
    {
        var results = new List<ValidationResult>();
        ValidateCore(results);
        foreach (var child in this)
        {
            if (child is ISelfValidatable validatable)
            {
                results.AddRange(validatable.Validate());
            }
        }
        return results;
    }

    /// <summary>是否有效</summary>
    [JsonIgnore]
    [ConfigureIgnore]
    [Browsable(false)]
    public bool IsValid => Validate().Count == 0;

    /// <summary>子类自定义验证逻辑</summary>
    protected virtual void ValidateCore(List<ValidationResult> results) { }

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
            foreach (var child in this)
            {
                if (child is IDisposable disposable)
                    disposable.Dispose();
            }
            Clear();
        }
        _disposed = true;
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        if (obj is ListConfigureBase<T> other)
            return Key == other.Key;
        return false;
    }

    /// <inheritdoc />
    public override int GetHashCode() => Key.GetHashCode();

    /// <inheritdoc />
    public override string ToString() => $"{Name} [{Key:N}] v{Version} ({Count} items)";
}
