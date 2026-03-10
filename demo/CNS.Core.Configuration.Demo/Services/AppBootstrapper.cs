using Autofac;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Autofac;
using CNS.Core.Configuration.ChangeDetection;
using CNS.Core.Configuration.Demo.Services.Modules;
using CNS.Core.Configuration.Events;
using CNS.Core.Configuration.Security;
using Microsoft.Extensions.Configuration;

namespace CNS.Core.Configuration.Demo.Services;

/// <summary>
/// 应用引导器 — 封装 Autofac 容器构建与应用初始化/关闭逻辑
/// </summary>
public sealed class AppBootstrapper
{
    private IContainer? _container;

    /// <summary>获取已构建的容器（仅在 Composition Root 使用）</summary>
    public IContainer Container => _container
        ?? throw new InvalidOperationException("容器尚未构建，请先调用 BuildContainer()");

    /// <summary>构建 Autofac 容器</summary>
    public IContainer BuildContainer()
    {
        var appConfig = new ConfigurationBuilder()
            .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
            .AddJsonFile("Config/appsettings.json", optional: false)
            .Build();

        var devicesPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "Config", "devices");

        var containerBuilder = new ContainerBuilder();

        // 一站式注册：核心服务 + 文件配置注入 + 容器填充器
        containerBuilder.AddConfigurationModule(appConfig, devicesPath);
        containerBuilder.AddConfiguredModules(appConfig);

        // ViewModel（项目特定）
        containerBuilder.RegisterModule<ViewModelModule>();

        _container = containerBuilder.Build();
        return _container;
    }

    /// <summary>初始化应用（库级三级初始化 + Demo 特有逻辑）</summary>
    public async Task InitializeAsync()
    {
        var c = Container;

        // Demo 特有：预设访问控制角色
        var accessControl = c.Resolve<ConfigAccessControl>();
        accessControl.SetUserRole("admin", ConfigAccessControl.RoleAdmin);
        accessControl.SetUserRole("engineer", ConfigAccessControl.RoleEngineer);
        accessControl.SetUserRole("operator", ConfigAccessControl.RoleOperator);

        // 库级三级初始化（目录 → System → Base → Recipe → 验证）
        var bootstrapper = c.Resolve<IConfigurationBootstrapper>();
        var result = await bootstrapper.InitializeAsync().ConfigureAwait(false);
        if (!result.IsSuccess)
            throw new InvalidOperationException($"配置初始化失败: {result.Message}");

        // 植入 Demo 测试数据（集合为空时生效，不覆盖已保存数据）
        DemoDataSeeder.Seed(c);

        // 标记基线快照
        var snapshotService = c.Resolve<ConfigSnapshotService>();
        snapshotService.MarkSaved();
    }

    /// <summary>关闭清理（库级三级关闭 + 资源释放）</summary>
    public async Task ShutdownAsync()
    {
        if (_container == null) return;

        var c = _container;

        // 库级三级关闭（保存 → 清理 → 备份）
        var bootstrapper = c.Resolve<IConfigurationBootstrapper>();
        await bootstrapper.ShutdownAsync().ConfigureAwait(false);

        var eventBus = c.Resolve<ConfigEventBus>();
        eventBus.Dispose();

        c.Dispose();
        _container = null;
    }
}
