using Chase.Core.Configuration.Models;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>变更检测器</summary>
public interface IConfigChangeDetector
{
    /// <summary>检测单个配置节的变更</summary>
    IReadOnlyList<ConfigDifference> DetectChanges(IConfigure current, IConfigure snapshot);

    /// <summary>检测多个配置节的变更</summary>
    IReadOnlyList<ConfigDifference> DetectChanges(IReadOnlyList<IConfigure> current, IReadOnlyList<IConfigure> snapshot);
}

/// <summary>快照对比服务</summary>
public interface IConfigSnapshotService
{
    /// <summary>捕获快照</summary>
    ConfigSnapshot CaptureSnapshot(string label);

    /// <summary>对比两个快照</summary>
    IReadOnlyList<ConfigDifference> Compare(ConfigSnapshot a, ConfigSnapshot b);

    /// <summary>与上次保存对比</summary>
    IReadOnlyList<ConfigDifference> CompareWithLastSaved();

    /// <summary>所有快照</summary>
    IReadOnlyList<ConfigSnapshot> Snapshots { get; }
}

/// <summary>Undo/Redo 服务</summary>
public interface IConfigUndoRedoService
{
    /// <summary>是否可撤销</summary>
    bool CanUndo { get; }

    /// <summary>是否可重做</summary>
    bool CanRedo { get; }

    /// <summary>记录变更</summary>
    void RecordChange(IConfigure section, string propertyName, object? oldValue, object? newValue);

    /// <summary>撤销</summary>
    void Undo();

    /// <summary>重做</summary>
    void Redo();

    /// <summary>清除历史</summary>
    void ClearHistory();

    /// <summary>撤销栈深度</summary>
    int UndoStackDepth { get; }
}
