namespace CNS.Core.Configuration.Models;

/// <summary>配置健康报告</summary>
public sealed class ConfigHealthReport
{
    /// <summary>是否健康</summary>
    public bool IsHealthy { get; init; }

    /// <summary>配置节总数</summary>
    public int TotalSections { get; init; }

    /// <summary>有效配置节数量</summary>
    public int ValidSections { get; init; }

    /// <summary>无效配置节数量</summary>
    public int InvalidSections { get; init; }

    /// <summary>存在未保存变更的配置节数量</summary>
    public int DirtySections { get; init; }

    /// <summary>运行时长</summary>
    public TimeSpan Uptime { get; init; }

    /// <summary>验证问题列表</summary>
    public IReadOnlyList<ValidationResult> Issues { get; init; } = Array.Empty<ValidationResult>();

    /// <summary>报告生成时间（UTC）</summary>
    public DateTime GeneratedAt { get; init; } = DateTime.UtcNow;
}

/// <summary>配置性能指标</summary>
public sealed class ConfigPerformanceMetrics
{
    /// <summary>最近一次加载耗时</summary>
    public TimeSpan LastLoadDuration { get; init; }

    /// <summary>最近一次保存耗时</summary>
    public TimeSpan LastSaveDuration { get; init; }

    /// <summary>内存占用字节数</summary>
    public long MemoryUsageBytes { get; init; }

    /// <summary>缓存命中次数</summary>
    public int CacheHitCount { get; init; }

    /// <summary>缓存未命中次数</summary>
    public int CacheMissCount { get; init; }

    /// <summary>累计加载次数</summary>
    public long LoadCount { get; init; }

    /// <summary>累计保存次数</summary>
    public long SaveCount { get; init; }

    /// <summary>运行时长</summary>
    public TimeSpan Uptime { get; init; }
}
