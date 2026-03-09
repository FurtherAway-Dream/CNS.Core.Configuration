using CNS.Core.Configuration.Models;
using CNS.Core.Result;

namespace CNS.Core.Configuration.Abstractions;

/// <summary>持久化存储接口</summary>
public interface IConfigurationStore : IConfigureContainer
{
    /// <summary>文件路径</summary>
    string FilePath { get; }

    /// <summary>配置层级</summary>
    ConfigurationTier Tier { get; }

    /// <summary>异步保存</summary>
    Task<RecordResult> SaveAsync(CancellationToken ct = default);

    /// <summary>异步加载</summary>
    Task<RecordResult> LoadAsync(CancellationToken ct = default);
}

/// <summary>Base 配置存储</summary>
public interface IBaseConfiguration : IConfigurationStore { }

/// <summary>Recipe 配置存储</summary>
public interface IRecipeConfiguration : IConfigurationStore
{
    /// <summary>当前配方 ID</summary>
    string CurrentRecipeId { get; }

    /// <summary>当前配方元数据</summary>
    RecipeMetadata CurrentMetadata { get; }

    /// <summary>是否有未保存的变更</summary>
    bool HasUnsavedChanges { get; }

    /// <summary>切换配方（filePath 为空时自动由 recipeId 推导）</summary>
    Task<RecordResult> SwitchAsync(string recipeId, string? filePath = null, CancellationToken ct = default);

    /// <summary>另存为</summary>
    Task<RecordResult> SaveAsAsync(string newRecipeId, RecipeMetadata metadata, string? filePath = null, CancellationToken ct = default);
}
