using Autofac;
using CNS.Core.Configuration.Autofac.Modules;
using Microsoft.Extensions.Configuration;

namespace CNS.Core.Configuration.Autofac;

/// <summary>
/// ContainerBuilder 扩展方法 — 一站式配置模块注册
/// </summary>
public static class ConfigurationContainerBuilderExtensions
{
    /// <summary>
    /// 注册核心配置服务（InMemoryConfigureContainer + 全部子服务）
    /// </summary>
    /// <param name="builder">Autofac ContainerBuilder</param>
    /// <param name="configuration">应用配置</param>
    /// <param name="options">服务选项（null 则全部启用）</param>
    /// <returns>ContainerBuilder（链式调用）</returns>
    public static ContainerBuilder AddConfigurationServices(
        this ContainerBuilder builder,
        IConfiguration configuration,
        ConfigurationServiceOptions? options = null)
    {
        builder.RegisterModule(
            new ConfigurationServiceModule(configuration, options));
        return builder;
    }

    /// <summary>
    /// 注册文件注入模块
    /// </summary>
    /// <param name="builder">Autofac ContainerBuilder</param>
    /// <param name="configPath">配置文件目录</param>
    /// <returns>ContainerBuilder（链式调用）</returns>
    public static ContainerBuilder AddFileInjection(
        this ContainerBuilder builder,
        string configPath)
    {
        builder.RegisterModule(new FileInjectionModule(configPath));
        return builder;
    }

    /// <summary>
    /// 注册文件注入模块（高级选项）
    /// </summary>
    /// <param name="builder">Autofac ContainerBuilder</param>
    /// <param name="options">文件注入选项</param>
    /// <returns>ContainerBuilder（链式调用）</returns>
    public static ContainerBuilder AddFileInjection(
        this ContainerBuilder builder,
        FileInjectionOptions options)
    {
        builder.RegisterModule(new FileInjectionModule(options));
        return builder;
    }

    /// <summary>
    /// 注册 IConfigure → IConfigureContainer 自动填充器
    /// </summary>
    /// <param name="builder">Autofac ContainerBuilder</param>
    /// <returns>ContainerBuilder（链式调用）</returns>
    public static ContainerBuilder AddConfigureContainerPopulator(
        this ContainerBuilder builder)
    {
        builder.RegisterType<ConfigureContainerPopulator>()
            .As<IStartable>()
            .SingleInstance();
        return builder;
    }

    /// <summary>
    /// 一站式注册：核心服务 + 文件配置注入 + 容器填充器
    /// </summary>
    /// <param name="builder">Autofac ContainerBuilder</param>
    /// <param name="configuration">应用配置</param>
    /// <param name="configPath">配置文件目录</param>
    /// <param name="serviceOptions">服务选项（null 则全部启用）</param>
    /// <returns>ContainerBuilder（链式调用）</returns>
    public static ContainerBuilder AddConfigurationModule(
        this ContainerBuilder builder,
        IConfiguration configuration,
        string configPath,
        ConfigurationServiceOptions? serviceOptions = null)
    {
        builder.AddConfigurationServices(configuration, serviceOptions);
        builder.AddFileInjection(configPath);
        builder.AddConfigureContainerPopulator();
        return builder;
    }

    /// <summary>
    /// 按配置加载外部模块程序集并注册模块。
    /// </summary>
    /// <param name="builder">Autofac ContainerBuilder</param>
    /// <param name="configuration">应用配置</param>
    /// <returns>ContainerBuilder（链式调用）</returns>
    public static ContainerBuilder AddConfiguredModules(
        this ContainerBuilder builder,
        IConfiguration configuration)
    {
        var options = configuration.GetSection("Modules").Get<ModuleLoadingOptions>()
            ?? new ModuleLoadingOptions();

        if (!options.Enabled)
            return builder;

        ConfiguredModuleLoader.LoadAndRegister(
            builder,
            options,
            AppDomain.CurrentDomain.BaseDirectory);

        return builder;
    }
}
