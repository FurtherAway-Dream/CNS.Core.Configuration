using Chase.Core.Configuration.Abstractions;

namespace Chase.Core.Configuration.ChangeDetection;

/// <summary>
/// 会话级撤销重做服务（Command 模式）
/// </summary>
public sealed class ConfigUndoRedoService : IConfigUndoRedoService
{
    private readonly Stack<UndoRedoEntry> _undoStack = new();
    private readonly Stack<UndoRedoEntry> _redoStack = new();
    private readonly int _maxDepth;

    /// <summary>
    /// 初始化撤销重做服务
    /// </summary>
    /// <param name="maxDepth">栈深度（默认 50）</param>
    public ConfigUndoRedoService(int maxDepth = 50)
    {
        _maxDepth = maxDepth;
    }

    /// <inheritdoc />
    public bool CanUndo => _undoStack.Count > 0;

    /// <inheritdoc />
    public bool CanRedo => _redoStack.Count > 0;

    /// <inheritdoc />
    public int UndoStackDepth => _undoStack.Count;

    /// <inheritdoc />
    public void RecordChange(IConfigure section, string propertyName, object? oldValue, object? newValue)
    {
        if (_undoStack.Count >= _maxDepth)
        {
            // 移除最旧的条目（转为数组操作）
            var items = _undoStack.ToArray();
            _undoStack.Clear();
            for (var i = items.Length - 2; i >= 0; i--)
                _undoStack.Push(items[i]);
        }

        _undoStack.Push(new UndoRedoEntry(section, propertyName, oldValue, newValue));
        _redoStack.Clear(); // 新操作清除 redo 栈
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (!CanUndo) return;

        var entry = _undoStack.Pop();
        var prop = entry.Section.GetType().GetProperty(entry.PropertyName);
        if (prop != null && prop.CanWrite)
        {
            prop.SetValue(entry.Section, entry.OldValue);
        }
        _redoStack.Push(entry);
    }

    /// <inheritdoc />
    public void Redo()
    {
        if (!CanRedo) return;

        var entry = _redoStack.Pop();
        var prop = entry.Section.GetType().GetProperty(entry.PropertyName);
        if (prop != null && prop.CanWrite)
        {
            prop.SetValue(entry.Section, entry.NewValue);
        }
        _undoStack.Push(entry);
    }

    /// <inheritdoc />
    public void ClearHistory()
    {
        _undoStack.Clear();
        _redoStack.Clear();
    }

    private sealed record UndoRedoEntry(
        IConfigure Section,
        string PropertyName,
        object? OldValue,
        object? NewValue);
}
