using Chase.Core.Abstractions;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Base;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Store;
using Chase.Core.Result;
using Microsoft.Extensions.Logging;

namespace Chase.Core.Configuration.Recipe;

/// <summary>
/// Recipe 配置实现（产品级，按产品/批次切换）
/// </summary>
public sealed class RecipeConfiguration : ConfigurationStoreBase, IRecipeConfiguration
{
    private readonly ILogger _logger;
    private readonly IObjectMapper? _mapper;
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
        : base(filePath, serializer, logger)
    {
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<RecipeConfiguration>();
        _mapper = mapper;
        _currentMetadata = new RecipeMetadata
        {
            RecipeId = _currentRecipeId,
            DisplayName = "Default",
            CreatedAt = DateTime.UtcNow,
            ModifiedAt = DateTime.UtcNow,
        };
    }

    /// <inheritdoc />
    public async Task<RecordResult> SwitchAsync(string recipeId, CancellationToken ct = default)
    {
        try
        {
            var recipePath = GetRecipePath(recipeId);
            if (!File.Exists(recipePath))
                return RecordResult.CreateFailed($"配方文件不存在: {recipePath}");

            // 反序列化目标配方
            var result = await Serializer.DeserializeAllAsync(recipePath, ct).ConfigureAwait(false);
            if (!result.IsSuccess)
                return RecordResult.CreateFailed(result.Message);

            var targetSections = result.Content!.Sections;

            // 按 Key 匹配并映射属性（指针不变）
            foreach (var target in targetSections)
            {
                var existing = this[target.Key];
                if (existing != null && _mapper != null)
                {
                    _mapper.Map(target, existing);
                }
                else if (existing != null)
                {
                    ConfigureCloner.CopyProperties(target, existing);
                }
                else
                {
                    Register(target);
                }
            }

            _currentRecipeId = recipeId;
            _hasUnsavedChanges = false;
            InvalidateCache();

            _logger.LogInformation("配方切换完成: {RecipeId}", recipeId);
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "配方切换失败: {RecipeId}", recipeId);
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<RecordResult> SaveAsAsync(string newRecipeId, RecipeMetadata metadata, CancellationToken ct = default)
    {
        try
        {
            var recipePath = GetRecipePath(newRecipeId);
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
