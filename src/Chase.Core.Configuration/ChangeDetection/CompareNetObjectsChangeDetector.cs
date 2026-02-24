using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using KellermanSoftware.CompareNetObjects;

namespace Chase.Core.Configuration.ChangeDetection;

/// <summary>
/// 基于 CompareNETObjects 的变更检测器
/// </summary>
public sealed class CompareNetObjectsChangeDetector : IConfigChangeDetector
{
    private readonly CompareLogic _compareLogic;

    /// <summary>
    /// 初始化变更检测器
    /// </summary>
    public CompareNetObjectsChangeDetector()
    {
        _compareLogic = new CompareLogic(new ComparisonConfig
        {
            MaxDifferences = 100,
            IgnoreObjectTypes = false,
            ComparePrivateFields = false,
            ComparePrivateProperties = false,
            MembersToIgnore = new List<string> { "IsDirty", "IsValid" },
        });
    }

    /// <inheritdoc />
    public IReadOnlyList<ConfigDifference> DetectChanges(IConfigure current, IConfigure snapshot)
    {
        var result = _compareLogic.Compare(snapshot, current);
        if (result.AreEqual)
            return Array.Empty<ConfigDifference>();

        return result.Differences.Select(d => new ConfigDifference
        {
            SectionKey = current.Key,
            SectionName = current.Name,
            PropertyPath = d.PropertyName,
            OldValue = d.Object1Value,
            NewValue = d.Object2Value,
            DiffType = DifferenceType.Modified,
        }).ToList();
    }

    /// <inheritdoc />
    public IReadOnlyList<ConfigDifference> DetectChanges(
        IReadOnlyList<IConfigure> current, IReadOnlyList<IConfigure> snapshot)
    {
        var results = new List<ConfigDifference>();
        var snapshotDict = snapshot.ToDictionary(s => s.Key);
        var currentDict = current.ToDictionary(s => s.Key);

        // 修改和删除
        foreach (var snap in snapshot)
        {
            if (currentDict.TryGetValue(snap.Key, out var cur))
            {
                results.AddRange(DetectChanges(cur, snap));
            }
            else
            {
                results.Add(new ConfigDifference
                {
                    SectionKey = snap.Key,
                    SectionName = snap.Name,
                    PropertyPath = "(section)",
                    OldValue = snap.Name,
                    NewValue = null,
                    DiffType = DifferenceType.Removed,
                });
            }
        }

        // 新增
        foreach (var cur in current)
        {
            if (!snapshotDict.ContainsKey(cur.Key))
            {
                results.Add(new ConfigDifference
                {
                    SectionKey = cur.Key,
                    SectionName = cur.Name,
                    PropertyPath = "(section)",
                    OldValue = null,
                    NewValue = cur.Name,
                    DiffType = DifferenceType.Added,
                });
            }
        }

        return results;
    }
}
