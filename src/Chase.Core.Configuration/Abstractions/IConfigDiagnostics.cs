using Chase.Core.Configuration.Models;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>配置诊断</summary>
public interface IConfigDiagnostics
{
    /// <summary>健康报告</summary>
    ConfigHealthReport GetHealthReport();

    /// <summary>性能指标</summary>
    ConfigPerformanceMetrics GetPerformanceMetrics();

    /// <summary>最近变更</summary>
    IReadOnlyList<ConfigDifference> GetRecentChanges(int count = 50);
}
