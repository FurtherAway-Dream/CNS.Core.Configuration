using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Identity;
using CNS.Core.Mvvm;

namespace CNS.Core.Configuration.Mvvm;

/// <summary>
/// 可绑定组合配置基类 — ObservableCollection 模式
/// </summary>
public abstract class BindableCompositeConfigureBase<T> : ViewModelBindableBase,
    IConfigure, ICompositeConfigure, ISelfValidatable, IEnumerable<T>, IDisposable
    where T : class, IConfigure
{
    private Guid _key;
    private string _name;
    private string _version = "1.0";
    private bool _isDirty;
    private bool _disposed;

    /// <summary>子项集合（可观察）</summary>
    [ConfigureItems]
    [Browsable(false)]
    public ObservableCollection<T> Children { get; } = new();


    /// <summary>初始化可绑定组合配置</summary>
    protected BindableCompositeConfigureBase()
    {
        _name = GetType().Name;
    }

    /// <summary>
    /// 初始化可绑定组合配置
    /// </summary>
    /// <param name="items">配置列表</param>
    protected BindableCompositeConfigureBase(IEnumerable<T> items):this() {
        foreach (var item in items) {
            this.AddItem(item);
        }
    }

    /// <summary>配置节唯一标识</summary>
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

    /// <summary>配置节名称</summary>
    public virtual string Name
    {
        get => _name;
        set { if (SetProperty(ref _name, value)) _isDirty = true; }
    }

    /// <summary>配置版本号</summary>
    public string Version { get => _version; set => _version = value; }

    /// <summary>是否已修改</summary>
    [JsonIgnore] [ConfigureIgnore] [Browsable(false)]
    public bool IsDirty { get => _isDirty; protected set => _isDirty = value; }

    /// <summary>子项类型</summary>
    [JsonIgnore] [ConfigureIgnore] [Browsable(false)]
    public Type ItemType => typeof(T);

    /// <summary>获取所有子项</summary>
    public IReadOnlyList<IConfigure> GetItems() => Children.Cast<IConfigure>().ToList();

    /// <summary>
    /// 设置属性并自动标脏
    /// </summary>
    protected bool SetConfigProperty<L>(ref L storage, L value, [CallerMemberName] string? propertyName = null) {
        var oldValue = storage;
        if (!SetProperty(ref storage, value, propertyName))
            return false;

        _isDirty = true;
        OnPropertyChanged(propertyName, oldValue, value);
        return true;
    }

    /// <summary>属性变更后回调（子类可重写以集成事件总线/UndoRedo）</summary>
    protected virtual void OnPropertyChanged<L>(string? propertyName, L oldValue, L newValue) { }

    /// <summary>添加子项</summary>
    public void AddItem(IConfigure item)
    {
        if (item is T typed) { Children.Add(typed); _isDirty = true; }
        else throw new ArgumentException($"期望 {typeof(T).Name}，实际 {item.GetType().Name}");
    }

    /// <summary>移除子项</summary>
    public bool RemoveItem(IConfigure item)
    {
        if (item is T typed && Children.Remove(typed)) { _isDirty = true; return true; }
        return false;
    }

    /// <summary>清空所有子项</summary>
    public void ClearItems() { if (Children.Count > 0) { Children.Clear(); _isDirty = true; } }

    /// <summary>清除脏标记</summary>
    public void ClearDirty() => _isDirty = false;

    /// <summary>恢复默认值</summary>
    public void RestoreDefault(object? param = null)
    {
        foreach (var child in Children) child.RestoreDefault(param);
        ClearDirty();
    }

    /// <summary>执行验证</summary>
    public IReadOnlyList<ValidationResult> Validate()
    {
        var results = new List<ValidationResult>();
        ValidateCore(results);
        foreach (var child in Children)
            if (child is ISelfValidatable v) results.AddRange(v.Validate());
        return results;
    }

    /// <summary>是否通过验证</summary>
    [JsonIgnore] [ConfigureIgnore] [Browsable(false)]
    public bool IsValid => Validate().Count == 0;

    /// <summary>子类验证逻辑</summary>
    protected virtual void ValidateCore(List<ValidationResult> results) { }

    /// <summary>获取子项枚举器</summary>
    public IEnumerator<T> GetEnumerator() => Children.GetEnumerator();

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>释放资源</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var child in Children)
            if (child is IDisposable d) d.Dispose();
        Children.Clear();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is BindableCompositeConfigureBase<T> o && Key == o.Key;

    /// <inheritdoc />
    public override int GetHashCode() => Key.GetHashCode();

    /// <inheritdoc />
    public override string ToString() => $"{Name} [{Key:N}] v{Version} ({Children.Count} items)";
}
