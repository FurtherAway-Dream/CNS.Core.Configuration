using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Identity;
using CNS.Core.Mvvm;

namespace CNS.Core.Configuration.Mvvm;

/// <summary>
/// 可绑定配置基类 — 继承 ViewModelBindableBase，支持 MVVM 绑定
/// <para>SetProperty 自动标脏 + 事件总线发布 + UndoRedo 记录</para>
/// </summary>
public abstract class BindableConfigureBase : ViewModelBindableBase, IConfigure, ISelfValidatable
{
    private Guid _key;
    private string _name;
    private string _version = "1.0";
    private bool _isDirty;

    /// <summary>
    /// 初始化可绑定配置基类
    /// </summary>
    protected BindableConfigureBase()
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
                _key =CreateKeyIdentity();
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
        set => SetConfigProperty(ref _name, value);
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

    /// <summary>清除脏标记</summary>
    public void ClearDirty() => _isDirty = false;

    /// <summary>恢复默认值</summary>
    public void RestoreDefault(object? param = null)
    {
        OnRestoreDefault(param);
        ClearDirty();
    }

    /// <summary>恢复默认值的实际实现</summary>
    protected virtual void OnRestoreDefault(object? param) { }

    /// <summary>
    /// 设置属性并自动标脏
    /// </summary>
    protected bool SetConfigProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        var oldValue = storage;
        if (!SetProperty(ref storage, value, propertyName))
            return false;

        _isDirty = true;
        OnPropertyChanged(propertyName, oldValue, value);
        return true;
    }

    /// <summary>属性变更后回调（子类可重写以集成事件总线/UndoRedo）</summary>
    protected virtual void OnPropertyChanged<T>(string? propertyName, T oldValue, T newValue) { }

    /// <summary>执行验证</summary>
    public IReadOnlyList<ValidationResult> Validate()
    {
        var results = new List<ValidationResult>();
        ValidateParameterRanges(results);
        ValidateCore(results);
        return results;
    }

    /// <summary>是否有效</summary>
    [JsonIgnore]
    [ConfigureIgnore]
    [Browsable(false)]
    public bool IsValid => Validate().Count == 0;

    /// <summary>子类自定义验证</summary>
    protected virtual void ValidateCore(List<ValidationResult> results) { }

    private void ValidateParameterRanges(List<ValidationResult> results)
    {
        var properties = GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var prop in properties)
        {
            var rangeAttr = prop.GetCustomAttribute<ParameterRangeAttribute>();
            if (rangeAttr == null) continue;

            var value = prop.GetValue(this);
            if (value == null) continue;

            var numericValue = Convert.ToDouble(value);
            if (numericValue < rangeAttr.Min || numericValue > rangeAttr.Max)
            {
                results.Add(new ValidationResult
                {
                    Severity = ValidationSeverity.Error,
                    Message = $"属性 '{prop.Name}' 的值 {numericValue} 超出范围 [{rangeAttr.Min}, {rangeAttr.Max}]",
                    PropertyName = prop.Name,
                    SectionName = Name,
                    SectionKey = Key
                });
            }
        }
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        if (obj is BindableConfigureBase other)
            return Key == other.Key;
        return false;
    }

    /// <inheritdoc />
    public override int GetHashCode() => Key.GetHashCode();

    /// <inheritdoc />
    public override string ToString() => $"{Name} [{Key:N}] v{Version}";
}
