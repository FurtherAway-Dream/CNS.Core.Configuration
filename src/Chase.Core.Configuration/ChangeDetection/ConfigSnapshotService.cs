using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Base;
using Chase.Core.Configuration.Models;

namespace Chase.Core.Configuration.ChangeDetection;

/// <summary>
/// 快照对比服务
/// </summary>
public sealed class ConfigSnapshotService : IConfigSnapshotService
{
    private readonly IConfigureContainer _container;
    private readonly IConfigChangeDetector _detector;
    private readonly List<ConfigSnapshot> _snapshots = new();
    private ConfigSnapshot? _lastSaved;

    /// <summary>
    /// 初始化快照服务
    /// </summary>
    public ConfigSnapshotService(IConfigureContainer container, IConfigChangeDetector detector)
    {
        _container = container;
        _detector = detector;
    }

    /// <inheritdoc />
    public ConfigSnapshot CaptureSnapshot(string label)
    {
        var sections = _container.Sections;
        var cloned = new List<IConfigure>();
        foreach (var section in sections)
        {
            if (section is ConfigureBase configBase)
                cloned.Add(configBase.Clone());
        }

        var snapshot = new ConfigSnapshot
        {
            Label = label,
            Timestamp = DateTime.UtcNow,
            Sections = cloned,
        };

        _snapshots.Add(snapshot);
        return snapshot;
    }

    /// <inheritdoc />
    public IReadOnlyList<ConfigDifference> Compare(ConfigSnapshot a, ConfigSnapshot b)
    {
        return _detector.DetectChanges(b.Sections, a.Sections);
    }

    /// <inheritdoc />
    public IReadOnlyList<ConfigDifference> CompareWithLastSaved()
    {
        if (_lastSaved == null)
            return Array.Empty<ConfigDifference>();

        var current = _container.Sections.ToList();
        return _detector.DetectChanges(current, _lastSaved.Sections);
    }

    /// <inheritdoc />
    public IReadOnlyList<ConfigSnapshot> Snapshots => _snapshots;

    /// <summary>标记当前状态为已保存</summary>
    public void MarkSaved()
    {
        _lastSaved = CaptureSnapshot("auto-save");
    }
}
