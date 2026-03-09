using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Identity;

namespace CNS.Core.Configuration.Demo.Models.Base;

/// <summary>
/// 运动轴配置（Base 级别）
/// </summary>
public sealed class MotionAxisConfig : BaseConfigureBase
{
    private double _speed = 100.0;
    private double _acceleration = 500.0;
    private double _deceleration = 500.0;
    private double _softLimitMin = -1000.0;
    private double _softLimitMax = 1000.0;
    private double _homeOffset;
    private int _axisIndex;
    private string _axisName = "";
    private string _axisType = "Linear";
    private bool _enabled = true;

    /// <summary>运动速度，单位 mm/s</summary>
    [ParameterRange(Min = 0, Max = 2000, Step = 10, Unit = "mm/s")]
    public double Speed
    {
        get => _speed;
        set => SetConfigProperty(ref _speed, value, 0.001);
    }

    /// <summary>加速度，单位 mm/s²</summary>
    [ParameterRange(Min = 0, Max = 5000, Step = 50, Unit = "mm/s²")]
    public double Acceleration
    {
        get => _acceleration;
        set => SetConfigProperty(ref _acceleration, value, 0.001);
    }

    /// <summary>减速度，单位 mm/s²</summary>
    [ParameterRange(Min = 0, Max = 5000, Step = 50, Unit = "mm/s²")]
    public double Deceleration
    {
        get => _deceleration;
        set => SetConfigProperty(ref _deceleration, value, 0.001);
    }

    /// <summary>软限位下限，单位 mm</summary>
    [ParameterRange(Min = -10000, Max = 0, Unit = "mm")]
    public double SoftLimitMin
    {
        get => _softLimitMin;
        set => SetConfigProperty(ref _softLimitMin, value, 0.001);
    }

    /// <summary>软限位上限，单位 mm</summary>
    [ParameterRange(Min = 0, Max = 10000, Unit = "mm")]
    public double SoftLimitMax
    {
        get => _softLimitMax;
        set => SetConfigProperty(ref _softLimitMax, value, 0.001);
    }

    /// <summary>原点偏移，单位 mm</summary>
    [ParameterRange(Min = -100, Max = 100, Step = 0.01, Unit = "mm")]
    public double HomeOffset
    {
        get => _homeOffset;
        set => SetConfigProperty(ref _homeOffset, value, 0.001);
    }

    /// <summary>轴号</summary>
    [ParameterRange(Min = 0, Max = 63, Step = 1)]
    public int AxisIndex
    {
        get => _axisIndex;
        set => SetConfigProperty(ref _axisIndex, value, InvalidateKey);
    }

    /// <summary>轴名称（如 X/Y/Z/R）</summary>
    public string AxisName
    {
        get => _axisName;
        set => SetConfigProperty(ref _axisName, value ?? string.Empty);
    }

    /// <summary>轴类型（Linear/Rotary）</summary>
    public string AxisType
    {
        get => _axisType;
        set => SetConfigProperty(ref _axisType, value ?? "Linear");
    }

    /// <summary>是否启用</summary>
    public bool Enabled
    {
        get => _enabled;
        set => SetConfigProperty(ref _enabled, value);
    }

    /// <inheritdoc />
    protected override Guid CreateKeyIdentity() => IdentityGenerator.Create<MotionAxisConfig>(AxisIndex);

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        Speed = 100.0;
        Acceleration = 500.0;
        Deceleration = 500.0;
        SoftLimitMin = -1000.0;
        SoftLimitMax = 1000.0;
        HomeOffset = 0;
        AxisIndex = 0;
        AxisName = "";
        AxisType = "Linear";
        Enabled = true;
    }
}
