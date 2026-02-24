namespace Chase.Core.Configuration.Models;

/// <summary>配置健康报告</summary>
public sealed class ConfigHealthReport
{
    public bool IsHealthy { get; init; }
    public int TotalSections { get; init; }
    public int ValidSections { get; init; }
    public int InvalidSections { get; init; }
    public int DirtySections { get; init; }
    public TimeSpan Uptime { get; init; }
    public IReadOnlyList<ValidationResult> Issues { get; init; } = Array.Empty<ValidationResult>();
    public DateTime GeneratedAt { get; init; } = DateTime.UtcNow;
}

/// <summary>配置性能指标</summary>
public sealed class ConfigPerformanceMetrics
{
    public TimeSpan LastLoadDuration { get; init; }
    public TimeSpan LastSaveDuration { get; init; }
    public long MemoryUsageBytes { get; init; }
    public int CacheHitCount { get; init; }
    public int CacheMissCount { get; init; }
    public long LoadCount { get; init; }
    public long SaveCount { get; init; }
    public TimeSpan Uptime { get; init; }
}
