using Autofac;
using CNS.Core.Configuration.Abstractions;

namespace CNS.Core.Configuration.Autofac;

/// <summary>
/// 容器自动填充器 — 在 Autofac 容器构建完成后，将所有 IConfigure 实例注册到 IConfigureContainer
/// </summary>
public sealed class ConfigureContainerPopulator : IStartable
{
    private readonly IConfigureContainer _container;
    private readonly IEnumerable<IConfigure> _configures;

    /// <summary>初始化容器填充器。</summary>
    /// <param name="container">配置容器</param>
    /// <param name="configures">所有已注册的 IConfigure 实例</param>
    public ConfigureContainerPopulator(
        IConfigureContainer container,
        IEnumerable<IConfigure> configures)
    {
        _container = container
            ?? throw new ArgumentNullException(nameof(container));
        _configures = configures
            ?? throw new ArgumentNullException(nameof(configures));
    }

    /// <inheritdoc />
    public void Start()
    {
        foreach (var configure in _configures)
        {
            _container.Register(configure);
        }
    }
}
