using CNS.Core.Abstractions;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Store;
using Microsoft.Extensions.Logging;

namespace CNS.Core.Configuration.Base;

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
    public BaseConfiguration(string filePath, IConfigureSerializer serializer, IObjectMapper? mapper = null, ILogger<BaseConfiguration>? logger = null)
        : base(filePath, serializer, mapper, logger)
    {
    }
}
