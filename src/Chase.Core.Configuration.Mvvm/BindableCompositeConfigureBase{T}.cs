using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Models.Attributes;
using Chase.Core.Identity;
using Chase.Core.Mvvm;

namespace Chase.Core.Configuration.Mvvm;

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

    protected BindableCompositeConfigureBase()
    {
        _name = GetType().Name;
    }

    [Browsable(false)]
    public Guid Key
    {
        get
        {
            if (_key == Guid.Empty)
                _key = IdentityGenerator.Create(GetType().FullName ?? GetType().Name);
            return _key;
        }
        set => _key = value;
    }

    public string Name
    {
        get => _name;
        set { if (SetProperty(ref _name, value)) _isDirty = true; }
    }

    public string Version { get => _version; set => _version = value; }

    [JsonIgnore] [ConfigureIgnore] [Browsable(false)]
    public bool IsDirty { get => _isDirty; protected set => _isDirty = value; }

    [JsonIgnore] [ConfigureIgnore] [Browsable(false)]
    public Type ItemType => typeof(T);

    public IReadOnlyList<IConfigure> GetItems() => Children.Cast<IConfigure>().ToList();

    public void AddItem(IConfigure item)
    {
        if (item is T typed) { Children.Add(typed); _isDirty = true; }
        else throw new ArgumentException($"期望 {typeof(T).Name}，实际 {item.GetType().Name}");
    }

    public bool RemoveItem(IConfigure item)
    {
        if (item is T typed && Children.Remove(typed)) { _isDirty = true; return true; }
        return false;
    }

    public void ClearItems() { if (Children.Count > 0) { Children.Clear(); _isDirty = true; } }

    public void ClearDirty() => _isDirty = false;

    public void RestoreDefault(object? param = null)
    {
        foreach (var child in Children) child.RestoreDefault(param);
        ClearDirty();
    }

    public IReadOnlyList<ValidationResult> Validate()
    {
        var results = new List<ValidationResult>();
        ValidateCore(results);
        foreach (var child in Children)
            if (child is ISelfValidatable v) results.AddRange(v.Validate());
        return results;
    }

    [JsonIgnore] [ConfigureIgnore] [Browsable(false)]
    public bool IsValid => Validate().Count == 0;

    protected virtual void ValidateCore(List<ValidationResult> results) { }

    public IEnumerator<T> GetEnumerator() => Children.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var child in Children)
            if (child is IDisposable d) d.Dispose();
        Children.Clear();
        GC.SuppressFinalize(this);
    }

    public override bool Equals(object? obj) => obj is BindableCompositeConfigureBase<T> o && Key == o.Key;
    public override int GetHashCode() => Key.GetHashCode();
    public override string ToString() => $"{Name} [{Key:N}] v{Version} ({Children.Count} items)";
}
