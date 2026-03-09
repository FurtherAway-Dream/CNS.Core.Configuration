namespace CNS.Core.Configuration.Abstractions;

/// <summary>
/// 设备配置标记接口 — 所有硬件设备配置的统一契约
/// <para>继承 <see cref="IBaseConfigure"/>，属于 Base 级别配置（不随 Recipe 切换）</para>
/// <para>用于 Autofac 自动收集所有设备配置并注入 DeviceConfigs 容器</para>
/// </summary>
public interface IDeviceConfig : IBaseConfigure { }
