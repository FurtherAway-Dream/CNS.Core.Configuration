using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;
using CNS.Core.Identity;

namespace CNS.Core.Configuration.Demo.Models.Base;

/// <summary>
/// 运动控制卡配置（组合 Base 级别，包含多个运动轴）
/// <para>轴通过构造函数注入，由 JSON 配置文件驱动（Autofac 自动解析 IEnumerable&lt;MotionAxisConfig&gt;）</para>
/// </summary>
public sealed class MotionControllerConfig : CompositeBaseConfigureBase<MotionAxisConfig>, IDeviceConfig
{
    private string _deviceId = "MC-001";
    private string _cardType = "GoogolTech";
    private bool _interpolationEnabled = true;
    private CommunicationConfig _communication = new() { Port = 8088 };

    /// <summary>默认构造函数（反序列化 / 属性注入场景）</summary>
    public MotionControllerConfig() { }

    /// <summary>通过 DI 注入运动轴</summary>
    /// <param name="axes">运动轴集合</param>
    public MotionControllerConfig(IEnumerable<MotionAxisConfig> axes) : base(axes) { }

    /// <summary>设备编号</summary>
    public string DeviceId
    {
        get => _deviceId;
        set => SetConfigProperty(ref _deviceId, value, InvalidateKey);
    }

    /// <summary>卡类型</summary>
    public string CardType
    {
        get => _cardType;
        set => SetConfigProperty(ref _cardType, value);
    }

    /// <summary>是否启用插补</summary>
    public bool InterpolationEnabled
    {
        get => _interpolationEnabled;
        set => SetConfigProperty(ref _interpolationEnabled, value);
    }

    /// <summary>通讯参数</summary>
    public CommunicationConfig Communication
    {
        get => _communication;
        set => SetConfigProperty(ref _communication, value ?? new CommunicationConfig { Port = 8088 });
    }

    /// <inheritdoc />
    protected override Guid CreateKeyIdentity() => IdentityGenerator.Create<MotionControllerConfig>(DeviceId);

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        DeviceId = "MC-001";
        CardType = "GoogolTech";
        InterpolationEnabled = true;
        Communication = new CommunicationConfig { Port = 8088 };
        foreach (var axis in Children) axis.RestoreDefault();
    }
}
