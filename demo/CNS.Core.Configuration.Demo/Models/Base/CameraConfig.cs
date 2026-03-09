using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Identity;

namespace CNS.Core.Configuration.Demo.Models.Base;

/// <summary>
/// 相机配置（Base 级别）
/// </summary>
public sealed class CameraConfig : BaseConfigureBase, IDeviceConfig
{
    private string _deviceId = "CAM-001";
    private int _width = 4096;
    private int _height = 3072;
    private double _pixelSize = 3.45;
    private int _exposureTime = 5000;
    private double _gain = 1.0;
    private int _triggerDelay;
    private string _serialNumber = "SN-20240101";
    private bool _enableHdr;
    private CommunicationConfig _communication = new() { Port = 5000 };

    /// <summary>设备编号</summary>
    public string DeviceId
    {
        get => _deviceId;
        set => SetConfigProperty(ref _deviceId, value, InvalidateKey);
    }

    /// <summary>IP地址</summary>
    [Sensitive(MaskStyle = MaskStyle.PartialMask)]
    public string IpAddress {
        get => _communication.IpAddress;
        set
        {
            var current = _communication.IpAddress;
            SetConfigProperty(ref current, value, () => _communication.IpAddress = current);
        }
    }

    /// <summary>图像宽度，单位 px</summary>
    [ParameterRange(Min = 640, Max = 16384, Step = 1, Unit = "px")]
    public int Width
    {
        get => _width;
        set => SetConfigProperty(ref _width, value);
    }

    /// <summary>图像高度，单位 px</summary>
    [ParameterRange(Min = 480, Max = 16384, Step = 1, Unit = "px")]
    public int Height
    {
        get => _height;
        set => SetConfigProperty(ref _height, value);
    }

    /// <summary>像素尺寸，单位 um</summary>
    [ParameterRange(Min = 1.0, Max = 20.0, Step = 0.01, Unit = "um")]
    public double PixelSize
    {
        get => _pixelSize;
        set => SetConfigProperty(ref _pixelSize, value, 0.001);
    }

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

    /// <summary>触发延迟，单位 us</summary>
    [ParameterRange(Min = 0, Max = 10000, Step = 10, Unit = "us")]
    public int TriggerDelay
    {
        get => _triggerDelay;
        set => SetConfigProperty(ref _triggerDelay, value);
    }

    /// <summary>序列号</summary>
    [Sensitive(MaskStyle = MaskStyle.FullMask)]
    public string SerialNumber
    {
        get => _serialNumber;
        set => SetConfigProperty(ref _serialNumber, value);
    }

    /// <summary>是否启用 HDR</summary>
    public bool EnableHdr
    {
        get => _enableHdr;
        set => SetConfigProperty(ref _enableHdr, value);
    }

    /// <summary>通讯参数</summary>
    public CommunicationConfig Communication
    {
        get => _communication;
        set => SetConfigProperty(ref _communication, value ?? new CommunicationConfig { Port = 5000 });
    }

    /// <inheritdoc />
    protected override Guid CreateKeyIdentity() => IdentityGenerator.Create<CameraConfig>(DeviceId);

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        DeviceId = "CAM-001";
        Communication = new CommunicationConfig { IpAddress = "192.168.1.100", Port = 5000 };
        Width = 4096;
        Height = 3072;
        PixelSize = 3.45;
        ExposureTime = 5000;
        Gain = 1.0;
        TriggerDelay = 0;
        SerialNumber = "SN-20240101";
        EnableHdr = false;
    }
}
