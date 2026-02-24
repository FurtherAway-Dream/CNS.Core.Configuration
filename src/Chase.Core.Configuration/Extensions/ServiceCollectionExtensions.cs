using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Audit;
using Chase.Core.Configuration.Backup;
using Chase.Core.Configuration.Batch;
using Chase.Core.Configuration.ChangeDetection;
using Chase.Core.Configuration.Diagnostics;
using Chase.Core.Configuration.Events;
using Chase.Core.Configuration.Format;
using Chase.Core.Configuration.Mapping;
using Chase.Core.Configuration.Migration;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Security;
using Chase.Core.Configuration.Serialization;
using Chase.Core.Configuration.Sync;
using Chase.Core.Configuration.Validation;

namespace Chase.Core.Configuration.Extensions;

/// <summary>
/// 配置模块 DI 扩展
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// 创建配置序列化器
    /// </summary>
    public static ConfigureSerializer CreateSerializer() => new();

    /// <summary>
    /// 创建配置事件总线
    /// </summary>
    public static ConfigEventBus CreateConfigEventBus() => new();

    /// <summary>
    /// 创建验证管线
    /// </summary>
    public static ValidationPipeline CreateValidationPipeline() => new();

    /// <summary>
    /// 创建变更检测器
    /// </summary>
    public static CompareNetObjectsChangeDetector CreateChangeDetector() => new();

    /// <summary>
    /// 创建撤销重做服务
    /// </summary>
    public static ConfigUndoRedoService CreateUndoRedoService(int maxDepth = 50) => new(maxDepth);

    /// <summary>
    /// 创建审计服务
    /// </summary>
    public static FileAuditTrailService CreateAuditService(string historyPath) => new(historyPath);

    /// <summary>
    /// 创建访问控制
    /// </summary>
    public static ConfigAccessControl CreateAccessControl() => new();

    /// <summary>
    /// 创建锁定服务
    /// </summary>
    public static ConfigLockService CreateLockService() => new();

    /// <summary>
    /// 创建备份服务
    /// </summary>
    public static DualPathBackupService CreateBackupService(string localBackupPath) => new(localBackupPath);

    /// <summary>
    /// 创建迁移器
    /// </summary>
    public static ChainConfigMigrator CreateMigrator() => new();

    /// <summary>
    /// 创建集合映射服务
    /// </summary>
    public static CollectionMappingService CreateCollectionMappingService(
        Chase.Core.Abstractions.IObjectMapper? mapper = null) => new(mapper);

    /// <summary>
    /// 创建格式注册表（含内置转换器）
    /// </summary>
    public static ConfigFormatRegistry CreateFormatRegistry()
    {
        var registry = new ConfigFormatRegistry();
        registry.Register(new XmlConfigConverter());
        registry.Register(new CsvConfigConverter());
        registry.Register(new SecsBinaryConverter());
        return registry;
    }

    /// <summary>
    /// 创建同步服务
    /// </summary>
    public static ConfigSyncService CreateSyncService(IConfigSyncTransport? transport = null) => new(transport);

    /// <summary>
    /// 创建路径配置
    /// </summary>
    public static ConfigurationPathOptions CreatePathOptions(string rootDirectory = @".\Config")
    {
        return new ConfigurationPathOptions { RootDirectory = rootDirectory };
    }
}
