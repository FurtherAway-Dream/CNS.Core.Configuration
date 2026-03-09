using CNS.Core.Configuration.Models;
using CNS.Core.Result;

namespace CNS.Core.Configuration.Abstractions;

/// <summary>配方库</summary>
public interface IRecipeLibrary
{
    /// <summary>所有配方元数据</summary>
    IReadOnlyList<RecipeMetadata> AllRecipes { get; }

    /// <summary>查询配方</summary>
    IReadOnlyList<RecipeMetadata> Query(Func<RecipeMetadata, bool> predicate);

    /// <summary>按显示名称查找配方（大小写不敏感）；可选按 category 过滤</summary>
    IReadOnlyList<RecipeMetadata> FindByDisplayName(string displayName, string? category = null);

    /// <summary>创建配方</summary>
    Task<RecordResult<string>> CreateAsync(RecipeMetadata metadata, IReadOnlyList<IConfigure> sections, CancellationToken ct = default);

    /// <summary>更新元数据</summary>
    Task<RecordResult> UpdateMetadataAsync(string recipeId, Action<RecipeMetadata> update, CancellationToken ct = default);

    /// <summary>删除配方</summary>
    Task<RecordResult> DeleteAsync(string recipeId, CancellationToken ct = default);

    /// <summary>导入配方</summary>
    Task<RecordResult> ImportAsync(string sourcePath, CancellationToken ct = default);

    /// <summary>导出配方</summary>
    Task<RecordResult> ExportAsync(string recipeId, string targetPath, CancellationToken ct = default);

    /// <summary>获取历史</summary>
    Task<RecordResult<IReadOnlyList<RecipeHistoryEntry>>> GetHistoryAsync(string recipeId, CancellationToken ct = default);

    /// <summary>获取配方数据文件完整路径（对不在索引中的 ID 回退到平铺路径）</summary>
    string GetFullPath(string recipeId);
}
