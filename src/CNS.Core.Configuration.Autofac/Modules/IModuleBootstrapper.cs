using Autofac;

namespace CNS.Core.Configuration.Autofac.Modules;

/// <summary>
/// 外部模块引导器接口。
/// </summary>
public interface IModuleBootstrapper
{
    /// <summary>
    /// 注册模块服务。
    /// </summary>
    /// <param name="builder">容器构建器</param>
    void Configure(ContainerBuilder builder);
}
