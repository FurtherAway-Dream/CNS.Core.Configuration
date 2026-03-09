using Autofac;
using CNS.Core.Configuration.Autofac;
using FluentAssertions;
using Microsoft.Extensions.Configuration;

namespace CNS.Core.Configuration.Autofac.Tests;

/// <summary>
/// 配置驱动模块加载测试。
/// </summary>
public sealed class ConfiguredModuleLoaderTests
{
    [Fact]
    public void AddConfiguredModules_Disabled_ShouldNotThrow()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Modules:Enabled"] = "false",
            })
            .Build();

        var builder = new ContainerBuilder();
        var act = () => builder.AddConfiguredModules(configuration);

        act.Should().NotThrow();
    }

    [Fact]
    public void AddConfiguredModules_MissingAssembly_ShouldThrow()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Modules:Enabled"] = "true",
                ["Modules:AllowPartialLoad"] = "false",
                ["Modules:SearchDirectories:0"] = "Modules",
                ["Modules:Assemblies:0"] = "NotExists.Module.dll",
            })
            .Build();

        var builder = new ContainerBuilder();
        var act = () => builder.AddConfiguredModules(configuration);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*NotExists.Module.dll*");
    }

    [Fact]
    public void AddConfiguredModules_MissingAssembly_AllowPartial_ShouldNotThrow()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Modules:Enabled"] = "true",
                ["Modules:AllowPartialLoad"] = "true",
                ["Modules:SearchDirectories:0"] = "Modules",
                ["Modules:Assemblies:0"] = "NotExists.Module.dll",
            })
            .Build();

        var builder = new ContainerBuilder();
        var act = () => builder.AddConfiguredModules(configuration);

        act.Should().NotThrow();
    }

    [Fact]
    public void AddConfiguredModules_ModuleWithOptionalCtor_ShouldLoad()
    {
        var assemblyPath = typeof(ConfiguredModuleLoaderTests).Assembly.Location;
        var assemblyName = Path.GetFileName(assemblyPath);
        var assemblyDirectory = Path.GetDirectoryName(assemblyPath)!;

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Modules:Enabled"] = "true",
                ["Modules:AllowPartialLoad"] = "false",
                ["Modules:SearchDirectories:0"] = assemblyDirectory,
                ["Modules:Assemblies:0"] = assemblyName,
            })
            .Build();

        var builder = new ContainerBuilder();
        builder.AddConfiguredModules(configuration);
        using var container = builder.Build();

        container.Resolve<OptionalCtorMarker>().UsedDefaultOptions.Should().BeTrue();
    }

    private sealed class OptionalCtorModule(OptionalCtorOptions? options = null) : Module
    {
        protected override void Load(ContainerBuilder builder)
        {
            builder.RegisterInstance(new OptionalCtorMarker(options is null));
        }
    }

    private sealed record OptionalCtorOptions;
    private sealed record OptionalCtorMarker(bool UsedDefaultOptions);
}
