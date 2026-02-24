namespace Chase.Core.Configuration.Models;

/// <summary>配方历史条目</summary>
public sealed class RecipeHistoryEntry
{
    /// <summary>配方 ID</summary>
    public required string RecipeId { get; init; }

    /// <summary>操作类型</summary>
    public required string Action { get; init; }

    /// <summary>操作时间 (UTC)</summary>
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    /// <summary>操作员</summary>
    public string OperatorId { get; init; } = string.Empty;

    /// <summary>描述</summary>
    public string Description { get; init; } = string.Empty;
}
