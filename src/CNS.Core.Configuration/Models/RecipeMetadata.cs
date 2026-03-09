namespace CNS.Core.Configuration.Models;

/// <summary>配方元数据</summary>
public sealed class RecipeMetadata
{
    /// <summary>配方 ID</summary>
    public required string RecipeId { get; set; }

    /// <summary>显示名称</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>描述</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>版本</summary>
    public string Version { get; set; } = "1.0";

    /// <summary>分类</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>标签</summary>
    public List<string> Tags { get; set; } = new();

    /// <summary>创建时间 (UTC)</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>最后修改时间 (UTC)</summary>
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;

    /// <summary>创建者</summary>
    public string CreatedBy { get; set; } = string.Empty;

    /// <summary>最后修改者</summary>
    public string ModifiedBy { get; set; } = string.Empty;

    /// <summary>是否已删除（软删除）</summary>
    public bool IsDeleted { get; set; }

    /// <summary>配方数据文件相对路径（相对于配方根目录，如 "AOI\abc12345.json"）</summary>
    public string RelativePath { get; set; } = string.Empty;
}
