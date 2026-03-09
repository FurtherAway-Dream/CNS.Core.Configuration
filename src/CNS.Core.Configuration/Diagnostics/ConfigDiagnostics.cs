using System.Diagnostics;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;

namespace CNS.Core.Configuration.Diagnostics;

/// <summary>
/// 配置诊断服务
/// </summary>
public sealed class ConfigDiagnostics : IConfigDiagnostics
{
    private readonly IConfigureContainer _container;
    private readonly IConfigChangeDetector? _changeDetector;
    private readonly List<ConfigDifference> _recentChanges = new();
    private readonly Stopwatch _uptime = Stopwatch.StartNew();
    private long _loadCount;
    private long _saveCount;

    /// <summary>
    /// 初始化诊断服务
    /// </summary>
    public ConfigDiagnostics(IConfigureContainer container, IConfigChangeDetector? changeDetector = null)
    {
        _container = container;
        _changeDetector = changeDetector;
    }

    /// <summary>记录加载操作</summary>
    public void RecordLoad() => Interlocked.Increment(ref _loadCount);

    /// <summary>记录保存操作</summary>
    public void RecordSave() => Interlocked.Increment(ref _saveCount);

    /// <summary>记录变更</summary>
    public void RecordChange(ConfigDifference diff)
    {
        lock (_recentChanges)
        {
            _recentChanges.Add(diff);
            // 最近变更记录上限，防止内存无限增长
            if (_recentChanges.Count > 200)
                _recentChanges.RemoveRange(0, _recentChanges.Count - 200);
        }
    }

    /// <inheritdoc />
    public ConfigHealthReport GetHealthReport()
    {
        var sections = _container.Sections;
        var dirtyCount = 0;
        var invalidCount = 0;

        foreach (var section in sections)
        {
            if (section is ISelfValidatable validatable && !validatable.IsValid)
                invalidCount++;
        }

        return new ConfigHealthReport
        {
            TotalSections = sections.Count,
            DirtySections = dirtyCount,
            InvalidSections = invalidCount,
            IsHealthy = invalidCount == 0,
            Uptime = _uptime.Elapsed,
        };
    }

    /// <inheritdoc />
    public ConfigPerformanceMetrics GetPerformanceMetrics()
    {
        return new ConfigPerformanceMetrics
        {
            LoadCount = _loadCount,
            SaveCount = _saveCount,
            Uptime = _uptime.Elapsed,
        };
    }

    /// <inheritdoc />
    public IReadOnlyList<ConfigDifference> GetRecentChanges(int count = 50)
    {
        lock (_recentChanges)
        {
            var skip = Math.Max(0, _recentChanges.Count - count);
            return _recentChanges.Skip(skip).ToList();
        }
    }
}
