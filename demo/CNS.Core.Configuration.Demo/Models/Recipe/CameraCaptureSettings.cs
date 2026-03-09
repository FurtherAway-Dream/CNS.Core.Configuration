using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models.Attributes;

namespace CNS.Core.Configuration.Demo.Models.Recipe;

/// <summary>
/// 相机采集设置（Recipe 级别）
/// </summary>
public sealed class CameraCaptureSettings : RecipeConfigureBase
{
    private int _exposureTime = 5000;
    private double _gain = 1.0;
    private bool _enableHdr;
    private int _hdrFrameCount = 3;
    private double _whiteBalanceR = 1.0;
    private double _whiteBalanceB = 1.0;

    /// <summary>曝光时间，单位 us</summary>
    [ParameterRange(Min = 100, Max = 100000, Step = 100, Unit = "us")]
    public int ExposureTime
    {
        get => _exposureTime;
        set => SetConfigProperty(ref _exposureTime, value);
    }

    /// <summary>增益</summary>
    [ParameterRange(Min = 0.1, Max = 16.0, Step = 0.1, Unit = "x")]
    public double Gain
    {
        get => _gain;
        set => SetConfigProperty(ref _gain, value, 0.001);
    }

    /// <summary>是否启用 HDR</summary>
    public bool EnableHdr
    {
        get => _enableHdr;
        set => SetConfigProperty(ref _enableHdr, value);
    }

    /// <summary>HDR 帧数</summary>
    [ParameterRange(Min = 2, Max = 10, Step = 1)]
    public int HdrFrameCount
    {
        get => _hdrFrameCount;
        set => SetConfigProperty(ref _hdrFrameCount, value);
    }

    /// <summary>白平衡 R 通道</summary>
    [ParameterRange(Min = 0.5, Max = 2.0, Step = 0.01)]
    public double WhiteBalanceR
    {
        get => _whiteBalanceR;
        set => SetConfigProperty(ref _whiteBalanceR, value, 0.001);
    }

    /// <summary>白平衡 B 通道</summary>
    [ParameterRange(Min = 0.5, Max = 2.0, Step = 0.01)]
    public double WhiteBalanceB
    {
        get => _whiteBalanceB;
        set => SetConfigProperty(ref _whiteBalanceB, value, 0.001);
    }

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        ExposureTime = 5000;
        Gain = 1.0;
        EnableHdr = false;
        HdrFrameCount = 3;
        WhiteBalanceR = 1.0;
        WhiteBalanceB = 1.0;
    }
}
