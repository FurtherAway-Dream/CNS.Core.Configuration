using Autofac;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Demo.Models.Base;
using CNS.Core.Configuration.Demo.Services;
using CNS.Core.Configuration.Demo.ViewModels;
using CNS.Core.Configuration.Tree;
namespace CNS.Core.Configuration.Demo.Services.Modules;

/// <summary>
/// ViewModel 注册模块 — 注册所有 ViewModel 为 Singleton + DeviceConfigs 容器
/// </summary>
public sealed class ViewModelModule : Module
{
    /// <inheritdoc />
    protected override void Load(ContainerBuilder builder)
    {
        // DeviceConfigs 通过构造函数注入 IEnumerable<IDeviceConfig>
        builder.RegisterType<DeviceConfigs>()
            .AsSelf()
            .As<IConfigure>()
            .Keyed<IConfigure>("DeviceConfigs")
            .SingleInstance();

        builder.RegisterType<AvaloniaFileDialogService>().As<IFileDialogService>().SingleInstance();

        builder.RegisterType<MainWindowViewModel>().AsSelf().SingleInstance();
        builder.RegisterType<ReflectionPropertyGridBuilder>().AsSelf().SingleInstance();
        builder.RegisterType<ConfigureTreeBuilder>().AsSelf().SingleInstance();
        builder.RegisterType<SystemConfigViewModel>().AsSelf().SingleInstance();
        builder.RegisterType<BaseConfigViewModel>().AsSelf().SingleInstance();
        builder.RegisterType<RecipeConfigViewModel>().AsSelf().SingleInstance();
        builder.RegisterType<SecurityViewModel>().AsSelf().SingleInstance();
        builder.RegisterType<AuditDiagnosticsViewModel>().AsSelf().SingleInstance();
        builder.RegisterType<EventBusBatchViewModel>().AsSelf().SingleInstance();
        builder.RegisterType<FormatBootstrapperViewModel>().AsSelf().SingleInstance();
    }
}
