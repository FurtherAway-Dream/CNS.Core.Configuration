using System.Text.Json;
using Chase.Core.Configuration;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Result;
using Microsoft.Extensions.Logging;

namespace Chase.Core.Configuration.Recipe;

/// <summary>
/// 配方库实现（flat 存储 + _index.json）
/// </summary>
public sealed class RecipeLibrary : IRecipeLibrary
{
    private readonly ILogger _logger;
    private static readonly JsonSerializerOptions s_jsonOptions = new() { WriteIndented = true };
    private readonly string _recipePath;
    private readonly string _indexPath;
    private List<RecipeMetadata> _index = new();

    /// <summary>
    /// 初始化配方库
    /// </summary>
    public RecipeLibrary(string recipePath, ILogger<RecipeLibrary>? logger = null)
    {
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<RecipeLibrary>();
        _recipePath = recipePath;
        _indexPath = Path.Combine(recipePath, "_index.json");

        if (!Directory.Exists(_recipePath))
            Directory.CreateDirectory(_recipePath);

        LoadIndex();
    }

    /// <inheritdoc />
    public IReadOnlyList<RecipeMetadata> AllRecipes => _index;

    /// <inheritdoc />
    public IReadOnlyList<RecipeMetadata> Query(Func<RecipeMetadata, bool> predicate)
        => _index.Where(predicate).ToList();

    /// <inheritdoc />
    public async Task<RecordResult<string>> CreateAsync(
        RecipeMetadata metadata, IReadOnlyList<IConfigure> sections, CancellationToken ct = default)
    {
        try
        {
            metadata.CreatedAt = DateTime.UtcNow;
            metadata.ModifiedAt = DateTime.UtcNow;

            _index.Add(metadata);
            await SaveIndexAsync(ct).ConfigureAwait(false);

            _logger.LogInformation("创建配方: {RecipeId}", metadata.RecipeId);
            return RecordResult<string>.CreateSuccess(metadata.RecipeId);
        }
        catch (Exception ex)
        {
            return RecordResult<string>.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<RecordResult> UpdateMetadataAsync(
        string recipeId, Action<RecipeMetadata> update, CancellationToken ct = default)
    {
        var meta = _index.FirstOrDefault(m => m.RecipeId == recipeId);
        if (meta == null) return RecordResult.CreateFailed($"配方不存在: {recipeId}");

        update(meta);
        meta.ModifiedAt = DateTime.UtcNow;
        await SaveIndexAsync(ct).ConfigureAwait(false);
        return RecordResult.CreateSuccess();
    }

    /// <inheritdoc />
    public async Task<RecordResult> DeleteAsync(string recipeId, CancellationToken ct = default)
    {
        var meta = _index.FirstOrDefault(m => m.RecipeId == recipeId);
        if (meta == null) return RecordResult.CreateFailed($"配方不存在: {recipeId}");

        meta.IsDeleted = true;
        meta.ModifiedAt = DateTime.UtcNow;
        await SaveIndexAsync(ct).ConfigureAwait(false);

        _logger.LogInformation("删除配方（软删除）: {RecipeId}", recipeId);
        return RecordResult.CreateSuccess();
    }

    /// <inheritdoc />
    public async Task<RecordResult> ImportAsync(string sourcePath, CancellationToken ct = default)
    {
        try
        {
            var fileName = Path.GetFileName(sourcePath);
            var destPath = Path.Combine(_recipePath, fileName);
            File.Copy(sourcePath, destPath, overwrite: true);
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<RecordResult> ExportAsync(string recipeId, string targetPath, CancellationToken ct = default)
    {
        try
        {
            var sourcePath = Path.Combine(_recipePath, $"{recipeId}.json");
            if (!File.Exists(sourcePath))
                return RecordResult.CreateFailed($"配方文件不存在: {sourcePath}");

            File.Copy(sourcePath, targetPath, overwrite: true);
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<RecordResult<IReadOnlyList<RecipeHistoryEntry>>> GetHistoryAsync(
        string recipeId, CancellationToken ct = default)
    {
        // 历史记录由 IAuditTrailService 提供
        return RecordResult<IReadOnlyList<RecipeHistoryEntry>>.CreateSuccess(Array.Empty<RecipeHistoryEntry>());
    }

    private void LoadIndex()
    {
        if (!File.Exists(_indexPath)) return;
        try
        {
            var json = File.ReadAllText(_indexPath);
            _index = JsonSerializer.Deserialize<List<RecipeMetadata>>(json, s_jsonOptions) ?? new();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "配方索引加载失败，使用空索引");
            _index = new();
        }
    }

    private async Task SaveIndexAsync(CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(_index, s_jsonOptions);
        await FileHelper.WriteAllTextAsync(_indexPath, json, ct).ConfigureAwait(false);
    }
}
