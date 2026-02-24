using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Store;
using Microsoft.Extensions.Logging;

namespace Chase.Core.Configuration.Base;

/// <summary>
/// Base 配置实现（设备级，不随产品切换）
/// </summary>
public sealed class BaseConfiguration : ConfigurationStoreBase, IBaseConfiguration
{
    /// <inheritdoc />
    public override ConfigurationTier Tier => ConfigurationTier.Base;

    /// <summary>
    /// 初始化 Base 配置
    /// </summary>
    public BaseConfiguration(string filePath, IConfigureSerializer serializer, ILogger<BaseConfiguration>? logger = null)
        : base(filePath, serializer, logger)
    {
    }
}
