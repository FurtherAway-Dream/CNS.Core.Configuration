using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models.Attributes;

namespace CNS.Core.Configuration.Demo.Models.Base;

/// <summary>
/// 运动安全配置（Base 级别）
/// </summary>
public sealed class MotionSafetyConfig : BaseConfigureBase, IDeviceConfig
{
    private bool _collisionDetectionEnabled = true;
    private double _safeZoneMinX = -500.0;
    private double _safeZoneMaxX = 500.0;
    private double _safeZoneMinY = -500.0;
    private double _safeZoneMaxY = 500.0;
    private double _maxForceLimit = 50.0;

    /// <summary>是否启用碰撞检测</summary>
    public bool CollisionDetectionEnabled
    {
        get => _collisionDetectionEnabled;
        set => SetConfigProperty(ref _collisionDetectionEnabled, value);
    }

    /// <summary>安全区域 X 下限，单位 mm</summary>
    [ParameterRange(Min = -5000, Max = 0, Unit = "mm")]
    public double SafeZoneMinX
    {
        get => _safeZoneMinX;
        set => SetConfigProperty(ref _safeZoneMinX, value, 0.001);
    }

    /// <summary>安全区域 X 上限，单位 mm</summary>
    [ParameterRange(Min = 0, Max = 5000, Unit = "mm")]
    public double SafeZoneMaxX
    {
        get => _safeZoneMaxX;
        set => SetConfigProperty(ref _safeZoneMaxX, value, 0.001);
    }

    /// <summary>安全区域 Y 下限，单位 mm</summary>
    [ParameterRange(Min = -5000, Max = 0, Unit = "mm")]
    public double SafeZoneMinY
    {
        get => _safeZoneMinY;
        set => SetConfigProperty(ref _safeZoneMinY, value, 0.001);
    }

    /// <summary>安全区域 Y 上限，单位 mm</summary>
    [ParameterRange(Min = 0, Max = 5000, Unit = "mm")]
    public double SafeZoneMaxY
    {
        get => _safeZoneMaxY;
        set => SetConfigProperty(ref _safeZoneMaxY, value, 0.001);
    }

    /// <summary>最大力限制，单位 N</summary>
    [ParameterRange(Min = 1, Max = 200, Step = 1, Unit = "N")]
    public double MaxForceLimit
    {
        get => _maxForceLimit;
        set => SetConfigProperty(ref _maxForceLimit, value, 0.001);
    }

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        CollisionDetectionEnabled = true;
        SafeZoneMinX = -500.0;
        SafeZoneMaxX = 500.0;
        SafeZoneMinY = -500.0;
        SafeZoneMaxY = 500.0;
        MaxForceLimit = 50.0;
    }
}
