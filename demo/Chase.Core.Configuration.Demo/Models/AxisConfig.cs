using Chase.Core.Configuration.Base;
using Chase.Core.Configuration.Models.Attributes;

namespace Chase.Core.Configuration.Demo.Models;

/// <summary>
/// 示例：运动轴配置（Base 级别）
/// </summary>
public sealed class AxisConfig : BaseConfigureBase
{
    private double _speed = 100.0;
    private double _acceleration = 500.0;
    private double _softLimitMin = -1000.0;
    private double _softLimitMax = 1000.0;

    [ParameterRange(Min = 0, Max = 2000, Step = 10, Unit = "mm/s")]
    public double Speed
    {
        get => _speed;
        set { if (Math.Abs(_speed - value) > 0.001) { _speed = value; MarkDirty(); } }
    }

    [ParameterRange(Min = 0, Max = 5000, Step = 50, Unit = "mm/s²")]
    public double Acceleration
    {
        get => _acceleration;
        set { if (Math.Abs(_acceleration - value) > 0.001) { _acceleration = value; MarkDirty(); } }
    }

    [ParameterRange(Min = -10000, Max = 0, Unit = "mm")]
    public double SoftLimitMin
    {
        get => _softLimitMin;
        set { if (Math.Abs(_softLimitMin - value) > 0.001) { _softLimitMin = value; MarkDirty(); } }
    }

    [ParameterRange(Min = 0, Max = 10000, Unit = "mm")]
    public double SoftLimitMax
    {
        get => _softLimitMax;
        set { if (Math.Abs(_softLimitMax - value) > 0.001) { _softLimitMax = value; MarkDirty(); } }
    }

    protected override void OnRestoreDefault(object? param)
    {
        Speed = 100.0;
        Acceleration = 500.0;
        SoftLimitMin = -1000.0;
        SoftLimitMax = 1000.0;
    }
}
