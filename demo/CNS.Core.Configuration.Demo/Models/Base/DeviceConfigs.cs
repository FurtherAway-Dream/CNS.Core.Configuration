using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;

namespace CNS.Core.Configuration.Demo.Models.Base;

/// <summary>
/// 设备配置容器（组合 Base 级别，包含所有设备子配置）
/// <para>通过 Autofac 自动收集所有 <see cref="IDeviceConfig"/> 实现并注入构造函数</para>
/// </summary>
public sealed class DeviceConfigs : CompositeBaseConfigureBase<IDeviceConfig>
{
    /// <summary>默认构造函数</summary>
    public DeviceConfigs() { }

    /// <summary>通过 DI 注入所有设备配置</summary>
    /// <param name="devices">所有已注册的设备配置</param>
    public DeviceConfigs(IEnumerable<IDeviceConfig> devices) : base(devices) { }

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        foreach (var child in Children) child.RestoreDefault();
    }
}
