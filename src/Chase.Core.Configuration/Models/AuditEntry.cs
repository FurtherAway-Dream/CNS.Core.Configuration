namespace Chase.Core.Configuration.Models;

/// <summary>审计条目</summary>
public sealed class AuditEntry
{
    /// <summary>条目 ID</summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>操作时间 (UTC)</summary>
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    /// <summary>操作员 ID</summary>
    public required string OperatorId { get; init; }

    /// <summary>操作类型</summary>
    public required string Action { get; init; }

    /// <summary>配置层级</summary>
    public ConfigurationTier Tier { get; init; }

    /// <summary>配方 ID</summary>
    public string? RecipeId { get; init; }

    /// <summary>变更详情</summary>
    public IReadOnlyList<ConfigDifference>? Changes { get; init; }

    /// <summary>描述</summary>
    public string Description { get; init; } = string.Empty;
}
