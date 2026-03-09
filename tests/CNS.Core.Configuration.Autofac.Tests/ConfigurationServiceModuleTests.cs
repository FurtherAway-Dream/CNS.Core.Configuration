using Autofac;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Autofac.Modules;
using CNS.Core.Configuration.Batch;
using CNS.Core.Configuration.ChangeDetection;
using CNS.Core.Configuration.Diagnostics;
using CNS.Core.Configuration.Events;
using CNS.Core.Configuration.Format;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Security;
using CNS.Core.Configuration.Serialization;
using CNS.Core.Configuration.Store;
using CNS.Core.Configuration.Validation;
using FluentAssertions;
using Microsoft.Extensions.Configuration;

namespace CNS.Core.Configuration.Autofac.Tests;

/// <summary>
/// ConfigurationServiceModule 单元测试
/// </summary>
public sealed class ConfigurationServiceModuleTests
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

    /// <summary>默认选项应注册所有服务</summary>
    [Fact]
    public void DefaultOptions_ShouldRegisterAllServices()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule(
            new ConfigurationServiceModule(CreateMinimalConfig()));
        using var container = builder.Build();

        container.IsRegistered<IConfigureContainer>().Should().BeTrue();
        container.IsRegistered<InMemoryConfigureContainer>().Should().BeTrue();
        container.IsRegistered<ConfigureSerializer>().Should().BeTrue();
        container.IsRegistered<ConfigurationPathOptions>().Should().BeTrue();
    }

    /// <summary>禁用变更检测时不应注册相关服务</summary>
    [Fact]
    public void DisableChangeDetection_ShouldNotRegister()
    {
        var options = new ConfigurationServiceOptions
        {
            EnableChangeDetection = false
        };
        var builder = new ContainerBuilder();
        builder.RegisterModule(
            new ConfigurationServiceModule(CreateMinimalConfig(), options));
        using var container = builder.Build();

        container.IsRegistered<ConfigSnapshotService>().Should().BeFalse();
        container.IsRegistered<ConfigUndoRedoService>().Should().BeFalse();
    }

    /// <summary>禁用安全时不应注册相关服务</summary>
    [Fact]
    public void DisableSecurity_ShouldNotRegister()
    {
        var options = new ConfigurationServiceOptions
        {
            EnableSecurity = false
        };
        var builder = new ContainerBuilder();
        builder.RegisterModule(
            new ConfigurationServiceModule(CreateMinimalConfig(), options));
        using var container = builder.Build();

        container.IsRegistered<ConfigAccessControl>().Should().BeFalse();
        container.IsRegistered<ConfigLockService>().Should().BeFalse();
        container.IsRegistered<ConfigEncryptionService>().Should().BeFalse();
    }

    /// <summary>禁用事件总线时不应注册</summary>
    [Fact]
    public void DisableEventBus_ShouldNotRegister()
    {
        var options = new ConfigurationServiceOptions
        {
            EnableEventBus = false
        };
        var builder = new ContainerBuilder();
        builder.RegisterModule(
            new ConfigurationServiceModule(CreateMinimalConfig(), options));
        using var container = builder.Build();

        container.IsRegistered<ConfigEventBus>().Should().BeFalse();
    }

    /// <summary>全部禁用时只保留核心服务</summary>
    [Fact]
    public void AllDisabled_ShouldOnlyRegisterCore()
    {
        var options = new ConfigurationServiceOptions
        {
            EnableChangeDetection = false,
            EnableValidation = false,
            EnableSecurity = false,
            EnableEventBus = false,
            EnableBatchOperations = false,
            EnableDiagnostics = false,
            EnableRecipeLibrary = false,
            EnableAuditTrail = false,
            EnableBackup = false,
            EnableFormatRegistry = false,
            EnableSystemConfig = false,
        };
        var builder = new ContainerBuilder();
        builder.RegisterModule(
            new ConfigurationServiceModule(CreateMinimalConfig(), options));
        using var container = builder.Build();

        // 核心始终注册
        container.IsRegistered<IConfigureContainer>().Should().BeTrue();
        container.IsRegistered<ConfigureSerializer>().Should().BeTrue();
        container.IsRegistered<ConfigurationPathOptions>().Should().BeTrue();

        // 可选服务未注册
        container.IsRegistered<ValidationPipeline>().Should().BeFalse();
        container.IsRegistered<ConfigBatchOperations>().Should().BeFalse();
        container.IsRegistered<ConfigDiagnostics>().Should().BeFalse();
        container.IsRegistered<ConfigFormatRegistry>().Should().BeFalse();
    }

    /// <summary>null configuration 应抛异常</summary>
    [Fact]
    public void NullConfiguration_ShouldThrow()
    {
        var act = () => new ConfigurationServiceModule(null!);
        act.Should().Throw<ArgumentNullException>();
    }
}