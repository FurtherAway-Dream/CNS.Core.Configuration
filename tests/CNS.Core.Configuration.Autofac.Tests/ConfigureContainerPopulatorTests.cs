using Autofac;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Autofac.Modules;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Store;
using FluentAssertions;
using Microsoft.Extensions.Configuration;

namespace CNS.Core.Configuration.Autofac.Tests;

/// <summary>
/// ConfigureContainerPopulator 单元测试
/// </summary>
public sealed class ConfigureContainerPopulatorTests
{
    /// <summary>填充器应将所有 IConfigure 注册到容器</summary>
    [Fact]
    public void Populator_ShouldRegisterAllConfigures()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConfigPaths:RootDirectory"] = Path.GetTempPath()
            })
            .Build();

        var builder = new ContainerBuilder();
        builder.AddConfigurationServices(config, new ConfigurationServiceOptions
        {
            EnableSystemConfig = false,
            EnableRecipeLibrary = false,
            EnableAuditTrail = false,
            EnableBackup = false,
        });
        builder.AddConfigureContainerPopulator();

        // 注册一个测试用 IConfigure
        builder.RegisterType<TestPopulatorConfigure>()
            .As<IConfigure>()
            .AsSelf()
            .SingleInstance();

        using var container = builder.Build();

        var configureContainer = container.Resolve<IConfigureContainer>();
        configureContainer.Sections.Should().HaveCount(1);
        configureContainer.Get<TestPopulatorConfigure>().Should().NotBeNull();
    }

    /// <summary>无 IConfigure 注册时容器应为空</summary>
    [Fact]
    public void NoConfigure_ShouldLeaveContainerEmpty()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConfigPaths:RootDirectory"] = Path.GetTempPath()
            })
            .Build();

        var builder = new ContainerBuilder();
        builder.AddConfigurationServices(config, new ConfigurationServiceOptions
        {
            EnableSystemConfig = false,
            EnableRecipeLibrary = false,
            EnableAuditTrail = false,
            EnableBackup = false,
        });
        builder.AddConfigureContainerPopulator();

        using var container = builder.Build();

        var configureContainer = container.Resolve<IConfigureContainer>();
        configureContainer.Sections.Should().BeEmpty();
    }
}

/// <summary>测试用配置类</summary>
internal sealed class TestPopulatorConfigure : ConfigureBase
{
    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param) { }
}