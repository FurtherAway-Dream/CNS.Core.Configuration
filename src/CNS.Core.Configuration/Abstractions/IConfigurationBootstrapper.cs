using CNS.Core.Result;

namespace CNS.Core.Configuration.Abstractions;

/// <summary>配置引导器 — 三级配置集中初始化/关闭/按需保存加载</summary>
public interface IConfigurationBootstrapper
{
    /// <summary>初始化（目录 → 迁移 → System → Base → Recipe → 验证 → 恢复）</summary>
    Task<RecordResult> InitializeAsync(CancellationToken ct = default);

    /// <summary>关闭（保存 → 清理 → 备份）</summary>
    Task<RecordResult> ShutdownAsync(CancellationToken ct = default);

    /// <summary>按需保存所有配置（System + Base + Recipe + 备份）</summary>
    Task<RecordResult> SaveAllAsync(CancellationToken ct = default);

    /// <summary>按需加载所有配置（System + Base + Recipe）</summary>
    Task<RecordResult> LoadAllAsync(CancellationToken ct = default);
}
