using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Identity;

namespace CNS.Core.Configuration.Demo.Models.Base;

/// <summary>
/// 解码器配置（Base 级别）
/// </summary>
public sealed class DecoderConfig : BaseConfigureBase, IDeviceConfig
{
    private string _deviceId = "DEC-001";
    private string _decoderType = "Linear";
    private double _resolution = 0.001;
    private int _countDirection = 1;
    private bool _referenceMarkEnabled = true;
    private CommunicationConfig _communication = new();

    /// <summary>设备编号</summary>
    public string DeviceId
    {
        get => _deviceId;
        set => SetConfigProperty(ref _deviceId, value, InvalidateKey);
    }

    /// <summary>解码类型</summary>
    public string DecoderType
    {
        get => _decoderType;
        set => SetConfigProperty(ref _decoderType, value);
    }

    /// <summary>分辨率，单位 mm/pulse</summary>
    [ParameterRange(Min = 0.0001, Max = 1.0, Step = 0.0001, Unit = "mm/pulse")]
    public double Resolution
    {
        get => _resolution;
        set => SetConfigProperty(ref _resolution, value, 0.00001);
    }

    /// <summary>计数方向（-1 或 1）</summary>
    public int CountDirection
    {
        get => _countDirection;
        set => SetConfigProperty(ref _countDirection, value);
    }

    /// <summary>是否启用参考标记</summary>
    public bool ReferenceMarkEnabled
    {
        get => _referenceMarkEnabled;
        set => SetConfigProperty(ref _referenceMarkEnabled, value);
    }

    /// <summary>通讯参数</summary>
    public CommunicationConfig Communication
    {
        get => _communication;
        set => SetConfigProperty(ref _communication, value ?? new CommunicationConfig());
    }

    /// <inheritdoc />
    protected override Guid CreateKeyIdentity() => IdentityGenerator.Create<DecoderConfig>(DeviceId);

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        DeviceId = "DEC-001";
        DecoderType = "Linear";
        Resolution = 0.001;
        CountDirection = 1;
        ReferenceMarkEnabled = true;
        Communication = new CommunicationConfig();
    }
}
