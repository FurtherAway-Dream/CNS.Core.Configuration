namespace CNS.Core.Configuration.Autofac.Modules;

/// <summary>
/// 配置服务模块选项 — 所有服务默认启用，消费者按需关闭
/// </summary>
public sealed class ConfigurationServiceOptions
{
    /// <summary>启用变更检测（含快照、撤销重做）</summary>
    public bool EnableChangeDetection { get; init; } = true;

    /// <summary>启用验证管线</summary>
    public bool EnableValidation { get; init; } = true;

    /// <summary>启用安全（访问控制、锁定、加密）</summary>
    public bool EnableSecurity { get; init; } = true;

    /// <summary>启用事件总线</summary>
    public bool EnableEventBus { get; init; } = true;

    /// <summary>启用批量操作</summary>
    public bool EnableBatchOperations { get; init; } = true;

    /// <summary>启用诊断</summary>
    public bool EnableDiagnostics { get; init; } = true;

    /// <summary>启用配方库</summary>
    public bool EnableRecipeLibrary { get; init; } = true;

    /// <summary>启用审计追踪</summary>
    public bool EnableAuditTrail { get; init; } = true;

    /// <summary>启用备份服务</summary>
    public bool EnableBackup { get; init; } = true;

    /// <summary>启用格式注册表（XML/CSV/SECS）</summary>
    public bool EnableFormatRegistry { get; init; } = true;

    /// <summary>启用 System 配置文件操作</summary>
    public bool EnableSystemConfig { get; init; } = true;

    /// <summary>启用引导器（三级配置集中初始化/关闭/按需保存加载）</summary>
    public bool EnableBootstrapper { get; init; } = true;

    /// <summary>撤销重做最大深度</summary>
    public int DefaultUndoRedoMaxDepth { get; init; } = 50;
}
