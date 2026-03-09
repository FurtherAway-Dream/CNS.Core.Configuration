using CNS.Core.Abstractions;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Store;
using CNS.Core.Result;
using Microsoft.Extensions.Logging;

namespace CNS.Core.Configuration.Recipe;

/// <summary>
/// Recipe 配置实现（产品级，按产品/批次切换）
/// </summary>
public sealed class RecipeConfiguration : ConfigurationStoreBase, IRecipeConfiguration
{
    private readonly ILogger _logger;
    private string _currentRecipeId = "default";
    private RecipeMetadata _currentMetadata;
    private bool _hasUnsavedChanges;

    /// <inheritdoc />
    public override ConfigurationTier Tier => ConfigurationTier.Recipe;

    /// <inheritdoc />
    public string CurrentRecipeId => _currentRecipeId;

    /// <inheritdoc />
    public RecipeMetadata CurrentMetadata => _currentMetadata;

    /// <inheritdoc />
    public bool HasUnsavedChanges => _hasUnsavedChanges;

    /// <summary>
    /// 初始化 Recipe 配置
    /// </summary>
    public RecipeConfiguration(string filePath, IConfigureSerializer serializer, IObjectMapper? mapper = null, ILogger<RecipeConfiguration>? logger = null)
        : base(filePath, serializer, mapper, logger)
    {
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<RecipeConfiguration>();
        _currentMetadata = new RecipeMetadata
        {
            RecipeId = _currentRecipeId,
            DisplayName = "Default",
            CreatedAt = DateTime.UtcNow,
            ModifiedAt = DateTime.UtcNow,
        };
    }

    /// <inheritdoc />
    public async Task<RecordResult> SwitchAsync(string recipeId, string? filePath = null, CancellationToken ct = default)
    {
        try
        {
            var recipePath = filePath ?? GetRecipePath(recipeId);
            if (!File.Exists(recipePath))
                return RecordResult.CreateFailed($"配方文件不存在: {recipePath}");

            // S1: 注册已知类型，确保反序列化时类型解析不失败
            RegisterKnownTypes();

            // 反序列化目标配方
            // 注意：此处不使用 ConfigureAwait(false)，以便 ApplySections 在调用方的同步上下文（UI 线程）上执行。
            // ApplySections 会触发 INotifyPropertyChanged，驱动 Avalonia 控件更新，必须在 UI 线程完成。
            var result = await Serializer.DeserializeAllAsync(recipePath, ct);
            if (!result.IsSuccess)
                return RecordResult.CreateFailed(result.Message);

            var report = result.Content!;

            // S2: 记录跳过节警告
            if (report.SkippedSections > 0)
                _logger.LogWarning("切换配方时跳过了 {Count} 个无法解析的节: {RecipeId}", report.SkippedSections, recipeId);

            // 复用基类 ApplySections（与 LoadAsync 完全相同的映射逻辑，加锁 + 孤立项保留）
            ApplySections(report.Sections);

            _currentRecipeId = recipeId;
            _hasUnsavedChanges = false;

            _logger.LogInformation("配方切换完成: {RecipeId}, {Count} 个配置节, {Warnings} 个警告",
                recipeId, report.Sections.Count, report.Warnings.Count);

            // S3: 通知 IPostLoadHandler（让子节点感知配方切换完成）
            NotifyPostLoad(Tier);

            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "配方切换失败: {RecipeId}", recipeId);
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<RecordResult> SaveAsAsync(string newRecipeId, RecipeMetadata metadata, string? filePath = null, CancellationToken ct = default)
    {
        try
        {
            var recipePath = filePath
                ?? (!string.IsNullOrEmpty(metadata.RelativePath)
                    ? Path.Combine(Path.GetDirectoryName(FilePath) ?? ".", metadata.RelativePath)
                    : GetRecipePath(newRecipeId));
            Directory.CreateDirectory(Path.GetDirectoryName(recipePath)!);
            var sections = Sections;
            var result = await Serializer.SerializeAllAsync(recipePath, sections, ct).ConfigureAwait(false);
            if (!result.IsSuccess)
                return RecordResult.CreateFailed(result.Message);

            _currentRecipeId = newRecipeId;
            _currentMetadata = metadata;
            _hasUnsavedChanges = false;

            _logger.LogInformation("配方另存为: {RecipeId}", newRecipeId);
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "配方另存为失败: {RecipeId}", newRecipeId);
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    private string GetRecipePath(string recipeId)
    {
        var dir = Path.GetDirectoryName(FilePath) ?? ".";
        return Path.Combine(dir, $"{recipeId}{Path.GetExtension(FilePath)}");
    }
}
