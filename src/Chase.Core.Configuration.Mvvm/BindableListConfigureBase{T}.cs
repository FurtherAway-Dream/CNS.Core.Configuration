using System.ComponentModel;
using System.Text.Json.Serialization;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Models.Attributes;
using Chase.Core.Identity;

namespace Chase.Core.Configuration.Mvvm;

/// <summary>
/// 可绑定列表配置基类 — 继承 List&lt;T&gt; + INotifyPropertyChanged
/// </summary>
public abstract class BindableListConfigureBase<T> : List<T>,
    IConfigure, ICompositeConfigure, ISelfValidatable, INotifyPropertyChanged, IDisposable
    where T : class, IConfigure
{
    private Guid _key;
    private string _name;
    private string _version = "1.0";
    private bool _isDirty;
    private bool _disposed;

    public event PropertyChangedEventHandler? PropertyChanged;

    protected BindableListConfigureBase() { _name = GetType().Name; }

    [Browsable(false)]
    public Guid Key
    {
        get { if (_key == Guid.Empty) _key = IdentityGenerator.Create(GetType().FullName ?? GetType().Name); return _key; }
        set => _key = value;
    }

    public string Name
    {
        get => _name;
        set { if (_name != value) { _name = value; _isDirty = true; OnPropertyChanged(nameof(Name)); } }
    }

    public string Version { get => _version; set => _version = value; }

    [JsonIgnore] [ConfigureIgnore] [Browsable(false)]
    public bool IsDirty { get => _isDirty; protected set => _isDirty = value; }

    [JsonIgnore] [ConfigureIgnore] [Browsable(false)]
    public Type ItemType => typeof(T);

    public IReadOnlyList<IConfigure> GetItems() => this.Cast<IConfigure>().ToList();
    public void AddItem(IConfigure item)
    {
        if (item is T typed) { Add(typed); _isDirty = true; }
        else throw new ArgumentException($"期望 {typeof(T).Name}");
    }
    public bool RemoveItem(IConfigure item)
    {
        if (item is T typed && Remove(typed)) { _isDirty = true; return true; }
        return false;
    }
    public void ClearItems() { if (Count > 0) { Clear(); _isDirty = true; } }
    public void ClearDirty() => _isDirty = false;

    public void RestoreDefault(object? param = null)
    {
        foreach (var child in this) child.RestoreDefault(param);
        ClearDirty();
    }

    public IReadOnlyList<ValidationResult> Validate()
    {
        var results = new List<ValidationResult>();
        ValidateCore(results);
        foreach (var child in this)
            if (child is ISelfValidatable v) results.AddRange(v.Validate());
        return results;
    }

    [JsonIgnore] [ConfigureIgnore] [Browsable(false)]
    public bool IsValid => Validate().Count == 0;

    protected virtual void ValidateCore(List<ValidationResult> results) { }

    protected bool SetProperty<TValue>(ref TValue storage, TValue value, [System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<TValue>.Default.Equals(storage, value)) return false;
        storage = value;
        _isDirty = true;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged(string? propertyName)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var child in this) if (child is IDisposable d) d.Dispose();
        Clear();
        GC.SuppressFinalize(this);
    }

    public override bool Equals(object? obj) => obj is BindableListConfigureBase<T> o && Key == o.Key;
    public override int GetHashCode() => Key.GetHashCode();
    public override string ToString() => $"{Name} [{Key:N}] v{Version} ({Count} items)";
}
