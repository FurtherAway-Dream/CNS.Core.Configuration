using ReactiveUI;

namespace CNS.Core.Configuration.Demo.ViewModels.Items;

/// <summary>
/// 属性表格项。
/// </summary>
public sealed class PropertyGridItem : ReactiveObject
{
    private readonly Func<string?, string?> _apply;
    private string? _value;
    private string? _error;

    /// <summary>
    /// 初始化 <see cref="PropertyGridItem"/> 的新实例。
    /// </summary>
    /// <param name="name">属性名称。</param>
    /// <param name="typeName">属性类型名称。</param>
    /// <param name="value">属性显示值。</param>
    /// <param name="isReadOnly">是否只读。</param>
    /// <param name="apply">应用新值并返回错误信息的回调。</param>
    public PropertyGridItem(
        string name,
        string typeName,
        string? value,
        bool isReadOnly,
        Func<string?, string?> apply)
    {
        Name = name;
        TypeName = typeName;
        _value = value;
        IsReadOnly = isReadOnly;
        _apply = apply;
    }

    /// <summary>
    /// 属性名称。
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// 属性类型名称。
    /// </summary>
    public string TypeName { get; }

    /// <summary>
    /// 指示该属性项是否只读。
    /// </summary>
    public bool IsReadOnly { get; }

    /// <summary>
    /// 当前值校验或应用时的错误信息。
    /// </summary>
    public string? Error
    {
        get => _error;
        private set => this.RaiseAndSetIfChanged(ref _error, value);
    }

    /// <summary>
    /// 属性显示值。
    /// </summary>
    public string? Value
    {
        get => _value;
        set
        {
            if (_value == value) return;
            var error = _apply(value);
            if (error != null)
            {
                Error = error;
                this.RaisePropertyChanged();
                return;
            }

            Error = null;
            this.RaiseAndSetIfChanged(ref _value, value);
        }
    }
}
