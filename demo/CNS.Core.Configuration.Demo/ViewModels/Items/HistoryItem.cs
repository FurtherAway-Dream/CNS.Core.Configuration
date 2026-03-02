using CNS.Core.Configuration.Models;

namespace CNS.Core.Configuration.Demo.ViewModels.Items;

/// <summary>
/// 配方修改历史条目 — UI 展示用。
/// </summary>
public sealed class HistoryItem
{
    /// <summary>操作时间</summary>
    public required string Timestamp { get; init; }

    /// <summary>操作类型</summary>
    public required string Action { get; init; }

    /// <summary>配方 ID</summary>
    public required string RecipeId { get; init; }

    /// <summary>操作人</summary>
    public required string User { get; init; }

    /// <summary>变更详情</summary>
    public required string Details { get; init; }

    /// <summary>从 AuditEntry 创建。</summary>
    public static HistoryItem FromAuditEntry(AuditEntry entry) => new()
    {
        Timestamp = entry.Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
        Action = entry.Action,
        RecipeId = entry.RecipeId ?? "-",
        User = entry.OperatorId,
        Details = entry.Description
            ?? (entry.Changes?.Count > 0
                ? $"{entry.Changes.Count} 处变更"
                : "-"),
    };
}
