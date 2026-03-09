using CNS.Core.Configuration.Models;

namespace CNS.Core.Configuration.Abstractions;

/// <summary>
/// 配置加载完成后的通知接口（S3）
/// <para>实现此接口的配置节将在 <see cref="IConfigurationStore.LoadAsync"/> 或切换完成后收到通知，
/// 可用于：跨节引用链接、延迟初始化、加载后自校验等。</para>
/// </summary>
public interface IPostLoadHandler
{
    /// <summary>配置加载/切换完成后调用</summary>
    /// <param name="tier">触发通知的配置层级</param>
    void OnAfterLoad(ConfigurationTier tier);
}
