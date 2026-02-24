using System.ComponentModel;
using System.Reflection;
using System.Text.Json.Serialization;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Models.Attributes;
using Chase.Core.Identity;

namespace Chase.Core.Configuration.Base;

/// <summary>
/// 配置节抽象基类 — 所有配置节的公共实现
/// <para>提供 Key 懒生成、Name 默认类型名、IsDirty 脏标记、RestoreDefault 模板方法、自验证、Clone/Snapshot</para>
/// </summary>
public abstract class ConfigureBase : IConfigure, ISelfValidatable
{
    private Guid _key;
    private string _name;
    private string _version = "1.0";
    private bool _isDirty;

    /// <summary>
    /// 初始化配置节基类
    /// </summary>
    protected ConfigureBase()
    {
        _name = GetType().Name;
    }

    /// <summary>唯一键（懒生成，基于类型名确定性 GUID）</summary>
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

    /// <summary>名称（默认类型名）</summary>
    public string Name
    {
        get => _name;
        set
        {
            if (_name != value)
            {
                _name = value;
                MarkDirty();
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

    /// <summary>恢复默认值</summary>
    public void RestoreDefault(object? param = null)
    {
        OnRestoreDefault(param);
        ClearDirty();
    }

    /// <summary>恢复默认值的实际实现（子类重写）</summary>
    protected virtual void OnRestoreDefault(object? param) { }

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

    /// <summary>子类自定义验证逻辑</summary>
    protected virtual void ValidateCore(List<ValidationResult> results) { }

    /// <summary>自动验证 [ParameterRange] 标记的属性</summary>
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
                    Message = $"属性 '{prop.Name}' 的值 {numericValue} 超出范围 [{rangeAttr.Min}, {rangeAttr.Max}]" +
                              (rangeAttr.Unit != null ? $" ({rangeAttr.Unit})" : ""),
                    PropertyName = prop.Name,
                    SectionName = Name,
                    SectionKey = Key
                });
            }
        }
    }

    /// <summary>创建当前配置的深拷贝</summary>
    public virtual ConfigureBase Clone()
    {
        return ConfigureCloner.DeepClone(this);
    }

    /// <summary>创建快照（用于变更检测）</summary>
    public virtual ConfigureBase Snapshot()
    {
        return Clone();
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        if (obj is ConfigureBase other)
            return Key == other.Key;
        return false;
    }

    /// <inheritdoc />
    public override int GetHashCode() => Key.GetHashCode();

    /// <inheritdoc />
    public override string ToString() => $"{Name} [{Key:N}] v{Version}";
}
