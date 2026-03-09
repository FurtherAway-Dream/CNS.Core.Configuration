using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Identity;

namespace CNS.Core.Configuration.Demo.Models.Base;

/// <summary>
/// PLC 通讯配置（Base 级别）
/// </summary>
public sealed class PlcCommunicationConfig : BaseConfigureBase, IDeviceConfig
{
    private string _deviceId = "PLC-001";
    private string _plcType = "Mitsubishi";
    private int _heartbeatIntervalMs = 1000;
    private bool _watchdogEnabled = true;
    private CommunicationConfig _communication = new() { Port = 4999 };

    /// <summary>设备编号</summary>
    public string DeviceId
    {
        get => _deviceId;
        set => SetConfigProperty(ref _deviceId, value, InvalidateKey);
    }

    /// <summary>
    /// PLC 类型
    /// </summary>
    public string PlcType
    {
        get => _plcType;
        set => SetConfigProperty(ref _plcType, value);
    }

    /// <summary>心跳间隔，单位 ms</summary>
    [ParameterRange(Min = 100, Max = 10000, Step = 100, Unit = "ms")]
    public int HeartbeatIntervalMs
    {
        get => _heartbeatIntervalMs;
        set => SetConfigProperty(ref _heartbeatIntervalMs, value);
    }

    /// <summary>是否启用看门狗</summary>
    public bool WatchdogEnabled
    {
        get => _watchdogEnabled;
        set => SetConfigProperty(ref _watchdogEnabled, value);
    }

    /// <summary>通讯参数</summary>
    public CommunicationConfig Communication
    {
        get => _communication;
        set => SetConfigProperty(ref _communication, value ?? new CommunicationConfig { Port = 4999 });
    }

    /// <inheritdoc />
    protected override Guid CreateKeyIdentity() => IdentityGenerator.Create<PlcCommunicationConfig>(DeviceId);

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        DeviceId = "PLC-001";
        PlcType = "Mitsubishi";
        HeartbeatIntervalMs = 1000;
        WatchdogEnabled = true;
        Communication = new CommunicationConfig { Port = 4999 };
    }
}
