using CNS.Core.Configuration.Models;

namespace CNS.Core.Configuration.Demo.ViewModels.Items;

/// <summary>
/// AuditEntry 的 UI 展示包装
/// </summary>
public sealed class AuditEntryItem
{
    /// <summary>操作时间</summary>
    public DateTime Timestamp { get; init; }

    /// <summary>操作员</summary>
    public string OperatorId { get; init; } = string.Empty;

    /// <summary>操作类型</summary>
    public string Action { get; init; } = string.Empty;

    /// <summary>配置层级</summary>
    public string Tier { get; init; } = string.Empty;

    /// <summary>配方 ID</summary>
    public string RecipeId { get; init; } = string.Empty;

    /// <summary>描述</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>从 AuditEntry 创建</summary>
    public static AuditEntryItem FromEntry(AuditEntry entry) => new()
    {
        Timestamp = entry.Timestamp,
        OperatorId = entry.OperatorId,
        Action = entry.Action,
        Tier = entry.Tier.ToString(),
        RecipeId = entry.RecipeId ?? string.Empty,
        Description = entry.Description,
    };
}
