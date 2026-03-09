using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;
using CNS.Core.Identity;

namespace CNS.Core.Configuration.Demo.Models.Base;

/// <summary>
/// 光源控制器配置（组合 Base 级别，包含多个光源通道）
/// <para>通道通过构造函数注入，由 JSON 配置文件 + injectChildren 驱动</para>
/// </summary>
public sealed class LightControllerConfig : CompositeBaseConfigureBase<LightSourceChannel>, IDeviceConfig
{
    private string _deviceId = "LIGHT-001";
    private CommunicationConfig _communication = new();

    /// <summary>默认构造函数（反序列化 / 属性注入场景）</summary>
    public LightControllerConfig() { }

    /// <summary>通过 DI 注入光源通道</summary>
    /// <param name="channels">光源通道集合</param>
    public LightControllerConfig(IEnumerable<LightSourceChannel> channels) : base(channels)
    {
        // 构造注入后立即对齐父级标识，避免子通道 Key 依赖外部文件字段
        OnDeviceIdChanged();
    }

    /// <summary>设备编号</summary>
    public string DeviceId
    {
        get => _deviceId;
        set => SetConfigProperty(ref _deviceId, value, OnDeviceIdChanged);
    }

    private void OnDeviceIdChanged()
    {
        InvalidateKey();
        // 父控制器有责任维护子通道的父级标识，确保 Key 全局唯一
        foreach (var ch in Children)
            ch.ParentDeviceId = _deviceId;
    }

    /// <inheritdoc />
    protected override void OnChildAdded(LightSourceChannel item)
    {
        item.ParentDeviceId = DeviceId;
    }

    /// <summary>通讯参数</summary>
    public CommunicationConfig Communication
    {
        get => _communication;
        set => SetConfigProperty(ref _communication, value ?? new CommunicationConfig());
    }

    /// <inheritdoc />
    protected override Guid CreateKeyIdentity() => IdentityGenerator.Create<LightControllerConfig>(DeviceId);

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        DeviceId = "LIGHT-001";
        Communication = new CommunicationConfig();
        foreach (var ch in Children) ch.RestoreDefault();
    }
}
