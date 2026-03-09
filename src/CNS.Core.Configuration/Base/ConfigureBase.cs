using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Identity;
using CNS.Core.Mvvm;

namespace CNS.Core.Configuration.Base;

/// <summary>
/// 属性值变更事件参数（携带旧值与新值，供 Undo/Redo 使用）
/// </summary>
public sealed class ConfigValueChangedEventArgs(string propertyName, object? oldValue, object? newValue) : EventArgs
{
    /// <summary>属性名</summary>
    public string PropertyName { get; } = propertyName;

    /// <summary>旧值</summary>
    public object? OldValue { get; } = oldValue;

    /// <summary>新值</summary>
    public object? NewValue { get; } = newValue;
}

/// <summary>
/// 配置节抽象基类 — 所有配置节的公共实现
/// <para>提供 Key 懒生成、Name 默认类型名、IsDirty 脏标记、RestoreDefault 模板方法、自验证、Clone/Snapshot</para>
/// </summary>
public abstract class ConfigureBase : ViewModelBindableBase, IConfigure, ISelfValidatable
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

    /// <summary>属性值发生变更时触发（携带旧值与新值），供 Undo/Redo 记录使用</summary>
    public event EventHandler<ConfigValueChangedEventArgs>? ConfigValueChanged;

    /// <summary>唯一键（懒生成，基于 <see cref="CreateKeyIdentity"/> 确定性 GUID）</summary>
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

    /// <summary>名称（默认类型名）</summary>
    public string Name
    {
        get => _name;
        set => SetConfigProperty(ref _name, value, InvalidateKey);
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

    /// <summary>
    /// 设置属性并标记为脏。
    /// </summary>
    /// <typeparam name="T">属性类型</typeparam>
    /// <param name="storage">字段引用</param>
    /// <param name="value">新值</param>
    /// <param name="afterSet">赋值后的扩展动作（可选）</param>
    /// <param name="comparer">相等比较器（可选）</param>
    /// <param name="propertyName">属性名（由调用方自动推断）</param>
    /// <returns>是否已更新</returns>
    protected bool SetConfigProperty<T>(
        ref T storage,
        T value,
        Action? afterSet = null,
        IEqualityComparer<T>? comparer = null,
        [CallerMemberName] string? propertyName = null)
    {
        comparer ??= EqualityComparer<T>.Default;
        if (comparer.Equals(storage, value))
            return false;

        var oldValue = (object?)storage;
        if (!SetProperty(ref storage, value, propertyName))
            return false;

        ConfigValueChanged?.Invoke(this, new ConfigValueChangedEventArgs(propertyName!, oldValue, (object?)storage));
        afterSet?.Invoke();
        MarkDirty();
        return true;
    }

    /// <summary>
    /// 设置 double 属性并按容差判断是否变化。
    /// </summary>
    /// <param name="storage">字段引用</param>
    /// <param name="value">新值</param>
    /// <param name="tolerance">容差</param>
    /// <param name="afterSet">赋值后的扩展动作（可选）</param>
    /// <param name="propertyName">属性名（由调用方自动推断）</param>
    /// <returns>是否已更新</returns>
    protected bool SetConfigProperty(
        ref double storage,
        double value,
        double tolerance,
        Action? afterSet = null,
        [CallerMemberName] string? propertyName = null)
    {
        if (Math.Abs(storage - value) <= tolerance)
            return false;

        var oldValue = (object)storage;
        if (!SetProperty(ref storage, value, propertyName))
            return false;

        ConfigValueChanged?.Invoke(this, new ConfigValueChangedEventArgs(propertyName!, oldValue, (object)storage));
        afterSet?.Invoke();
        MarkDirty();
        return true;
    }

    /// <summary>
    /// 设置 float 属性并按容差判断是否变化。
    /// </summary>
    /// <param name="storage">字段引用</param>
    /// <param name="value">新值</param>
    /// <param name="tolerance">容差</param>
    /// <param name="afterSet">赋值后的扩展动作（可选）</param>
    /// <param name="propertyName">属性名（由调用方自动推断）</param>
    /// <returns>是否已更新</returns>
    protected bool SetConfigProperty(
        ref float storage,
        float value,
        float tolerance,
        Action? afterSet = null,
        [CallerMemberName] string? propertyName = null)
    {
        if (Math.Abs(storage - value) <= tolerance)
            return false;

        var oldValue = (object)storage;
        if (!SetProperty(ref storage, value, propertyName))
            return false;

        ConfigValueChanged?.Invoke(this, new ConfigValueChangedEventArgs(propertyName!, oldValue, (object)storage));
        afterSet?.Invoke();
        MarkDirty();
        return true;
    }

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
