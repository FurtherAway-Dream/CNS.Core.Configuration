using Autofac;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Autofac.Modules;
using CNS.Core.Configuration.Bootstrapper;
using CNS.Core.Configuration.SystemConfig;
using FluentAssertions;
using Microsoft.Extensions.Configuration;

namespace CNS.Core.Configuration.Autofac.Tests;

/// <summary>
/// ConfigurationBootstrapper 注册与解析测试
/// </summary>
public sealed class ConfigurationBootstrapperRegistrationTests
{
    private static IConfiguration CreateMinimalConfig()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConfigPaths:RootDirectory"] = Path.GetTempPath()
            })
            .Build();
    }

    /// <summary>默认选项应注册 IConfigurationBootstrapper</summary>
    [Fact]
    public void DefaultOptions_ShouldResolveBootstrapper()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule(
            new ConfigurationServiceModule(CreateMinimalConfig()));
        using var container = builder.Build();

        container.IsRegistered<IConfigurationBootstrapper>().Should().BeTrue();
    }

    /// <summary>默认选项应注册 IBaseConfiguration</summary>
    [Fact]
    public void DefaultOptions_ShouldResolveBaseConfiguration()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule(
            new ConfigurationServiceModule(CreateMinimalConfig()));
        using var container = builder.Build();

        container.IsRegistered<IBaseConfiguration>().Should().BeTrue();
    }

    /// <summary>默认选项应注册 IRecipeConfiguration</summary>
    [Fact]
    public void DefaultOptions_ShouldResolveRecipeConfiguration()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule(
            new ConfigurationServiceModule(CreateMinimalConfig()));
        using var container = builder.Build();

        container.IsRegistered<IRecipeConfiguration>().Should().BeTrue();
    }

    /// <summary>默认选项应注册 ISettingsFileOperation</summary>
    [Fact]
    public void DefaultOptions_ShouldResolveSettingsFileOperation()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule(
            new ConfigurationServiceModule(CreateMinimalConfig()));
        using var container = builder.Build();

        container.IsRegistered<ISettingsFileOperation>().Should().BeTrue();
    }

    /// <summary>禁用 Bootstrapper 时不应注册</summary>
    [Fact]
    public void DisableBootstrapper_ShouldNotRegister()
    {
        var options = new ConfigurationServiceOptions
        {
            EnableBootstrapper = false
        };
        var builder = new ContainerBuilder();
        builder.RegisterModule(
            new ConfigurationServiceModule(CreateMinimalConfig(), options));
        using var container = builder.Build();

        container.IsRegistered<IConfigurationBootstrapper>().Should().BeFalse();
    }

    /// <summary>Bootstrapper 解析实例应为 ConfigurationBootstrapper</summary>
    [Fact]
    public void ResolvedBootstrapper_ShouldBeCorrectType()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule(
            new ConfigurationServiceModule(CreateMinimalConfig()));
        using var container = builder.Build();

        var bootstrapper = container.Resolve<IConfigurationBootstrapper>();
        bootstrapper.Should().BeOfType<ConfigurationBootstrapper>();
    }

    /// <summary>IBackupService 应可解析</summary>
    [Fact]
    public void DefaultOptions_ShouldResolveBackupService()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule(
            new ConfigurationServiceModule(CreateMinimalConfig()));
        using var container = builder.Build();

        container.IsRegistered<IBackupService>().Should().BeTrue();
    }

    /// <summary>IValidationPipeline 应可解析</summary>
    [Fact]
    public void DefaultOptions_ShouldResolveValidationPipeline()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule(
            new ConfigurationServiceModule(CreateMinimalConfig()));
        using var container = builder.Build();

        container.IsRegistered<IValidationPipeline>().Should().BeTrue();
    }
}