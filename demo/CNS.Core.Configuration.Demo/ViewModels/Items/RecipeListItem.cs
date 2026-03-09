using CNS.Core.Configuration.Models;

namespace CNS.Core.Configuration.Demo.ViewModels.Items;

/// <summary>
/// RecipeMetadata 的 UI 展示包装
/// </summary>
public sealed class RecipeListItem
{
    /// <summary>配方 ID</summary>
    public string RecipeId { get; init; } = string.Empty;

    /// <summary>显示名称</summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>版本</summary>
    public string Version { get; init; } = string.Empty;

    /// <summary>分类</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>创建时间</summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>最后修改时间</summary>
    public DateTime ModifiedAt { get; init; }

    /// <summary>是否已删除</summary>
    public bool IsDeleted { get; init; }

    /// <summary>从 RecipeMetadata 创建</summary>
    public static RecipeListItem FromMetadata(RecipeMetadata meta) => new()
    {
        RecipeId = meta.RecipeId,
        DisplayName = meta.DisplayName,
        Version = meta.Version,
        Category = meta.Category,
        CreatedAt = meta.CreatedAt,
        ModifiedAt = meta.ModifiedAt,
        IsDeleted = meta.IsDeleted,
    };
}
