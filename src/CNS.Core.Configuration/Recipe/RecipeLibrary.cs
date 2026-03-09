using System.Text.Json;
using CNS.Core.Configuration;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Result;
using Microsoft.Extensions.Logging;

namespace CNS.Core.Configuration.Recipe;

/// <summary>
/// 配方库实现（分级存储 {category}/{recipeId}.json + _index.json）
/// </summary>
public sealed class RecipeLibrary : IRecipeLibrary
{
    private readonly ILogger _logger;
    private readonly IConfigureSerializer? _serializer;
    private static readonly JsonSerializerOptions s_jsonOptions = new() { WriteIndented = true };
    private readonly string _recipePath;
    private readonly string _indexPath;
    private List<RecipeMetadata> _index = new();

    /// <summary>
    /// 初始化配方库
    /// </summary>
    public RecipeLibrary(string recipePath, IConfigureSerializer? serializer = null, ILogger<RecipeLibrary>? logger = null)
    {
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<RecipeLibrary>();
        _serializer = serializer;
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
    public IReadOnlyList<RecipeMetadata> FindByDisplayName(string displayName, string? category = null)
        => _index.Where(m =>
            !m.IsDeleted &&
            string.Equals(m.DisplayName, displayName, StringComparison.OrdinalIgnoreCase) &&
            (category == null || string.Equals(m.Category, category, StringComparison.OrdinalIgnoreCase))
        ).ToList();

    /// <inheritdoc />
    public string GetFullPath(string recipeId)
    {
        var meta = _index.FirstOrDefault(m => m.RecipeId == recipeId);
        if (meta == null || string.IsNullOrEmpty(meta.RelativePath))
            return Path.Combine(_recipePath, $"{recipeId}.json");  // 平铺回退（向后兼容）
        return Path.Combine(_recipePath, meta.RelativePath);
    }

    /// <inheritdoc />
    public async Task<RecordResult<string>> CreateAsync(
        RecipeMetadata metadata, IReadOnlyList<IConfigure> sections, CancellationToken ct = default)
    {
        try
        {
            metadata.CreatedAt = DateTime.UtcNow;
            metadata.ModifiedAt = DateTime.UtcNow;

            // 计算并设置相对路径（DisplayName 作为文件名）
            if (string.IsNullOrEmpty(metadata.RelativePath))
                metadata.RelativePath = ComputeRelativePath(metadata);

            // 碰撞检测：同 Category 内 DisplayName 唯一
            if (!string.IsNullOrEmpty(metadata.DisplayName))
            {
                var cat = SanitizeFolderName(metadata.Category);
                var duplicate = _index.FirstOrDefault(m =>
                    !m.IsDeleted &&
                    string.Equals(SanitizeFolderName(m.Category), cat, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(m.DisplayName, metadata.DisplayName, StringComparison.OrdinalIgnoreCase));
                if (duplicate != null)
                    return RecordResult<string>.CreateFailed($"同分类下已存在同名配方: '{metadata.DisplayName}'（ID={duplicate.RecipeId}）");
            }

            // 创建分类目录并写入数据文件
            if (_serializer != null)
            {
                var fullPath = Path.Combine(_recipePath, metadata.RelativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                var writeResult = await _serializer.SerializeAllAsync(fullPath, sections, ct).ConfigureAwait(false);
                if (!writeResult.IsSuccess)
                    return RecordResult<string>.CreateFailed(writeResult.Message);
            }

            _index.Add(metadata);
            await SaveIndexAsync(ct).ConfigureAwait(false);

            _logger.LogInformation("创建配方: {RecipeId} → {RelativePath}", metadata.RecipeId, metadata.RelativePath);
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

        var oldRelativePath = meta.RelativePath;
        var oldDisplayName = meta.DisplayName;

        update(meta);
        meta.ModifiedAt = DateTime.UtcNow;

        // DisplayName 变更时重命名数据文件并更新 RelativePath
        if (!string.Equals(meta.DisplayName, oldDisplayName, StringComparison.Ordinal)
            && !string.IsNullOrEmpty(meta.DisplayName))
        {
            var newRelativePath = ComputeRelativePath(meta);
            if (!string.Equals(oldRelativePath, newRelativePath, StringComparison.OrdinalIgnoreCase))
            {
                var oldFull = Path.Combine(_recipePath, oldRelativePath);
                var newFull = Path.Combine(_recipePath, newRelativePath);
                if (File.Exists(oldFull))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(newFull)!);
                    if (!File.Exists(newFull))
                        File.Move(oldFull, newFull);
                }
                meta.RelativePath = newRelativePath;
            }
        }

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
    public Task<RecordResult> ImportAsync(string sourcePath, CancellationToken ct = default)
    {
        try
        {
            var fileName = Path.GetFileName(sourcePath);
            var destPath = Path.Combine(_recipePath, fileName);
            File.Copy(sourcePath, destPath, overwrite: true);
            return Task.FromResult(RecordResult.CreateSuccess());
        }
        catch (Exception ex)
        {
            return Task.FromResult(RecordResult.CreateFailed(ex.Message));
        }
    }

    /// <inheritdoc />
    public Task<RecordResult> ExportAsync(string recipeId, string targetPath, CancellationToken ct = default)
    {
        try
        {
            var sourcePath = GetFullPath(recipeId);
            if (!File.Exists(sourcePath))
                return Task.FromResult(RecordResult.CreateFailed($"配方文件不存在: {sourcePath}"));

            File.Copy(sourcePath, targetPath, overwrite: true);
            return Task.FromResult(RecordResult.CreateSuccess());
        }
        catch (Exception ex)
        {
            return Task.FromResult(RecordResult.CreateFailed(ex.Message));
        }
    }

    /// <inheritdoc />
    public Task<RecordResult<IReadOnlyList<RecipeHistoryEntry>>> GetHistoryAsync(
        string recipeId, CancellationToken ct = default)
    {
        return Task.FromResult(RecordResult<IReadOnlyList<RecipeHistoryEntry>>.CreateSuccess(Array.Empty<RecipeHistoryEntry>()));
    }

    // ── Private helpers ────────────────────────────────────────────────────

    /// <summary>根据元数据计算相对路径：{sanitizedCategory}\{sanitizedDisplayName|recipeId}.json</summary>
    private static string ComputeRelativePath(RecipeMetadata metadata)
    {
        var cat = SanitizeFolderName(metadata.Category);
        var name = string.IsNullOrWhiteSpace(metadata.DisplayName)
            ? metadata.RecipeId
            : SanitizeFileName(metadata.DisplayName);
        return Path.Combine(cat, $"{name}.json");
    }

    /// <summary>将字符串转换为合法的文件名（替换非法字符为 _）</summary>
    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = name.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
            if (Array.IndexOf(invalid, chars[i]) >= 0 || chars[i] == ' ')
                chars[i] = '_';
        return new string(chars).Trim('_');
    }

    /// <summary>将分类名转换为合法文件夹名（保留字母数字下划线，其余换成下划线；空则用 General）</summary>
    private static string SanitizeFolderName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "General";
        var invalid = Path.GetInvalidFileNameChars();
        var sanitized = string.Concat(name.Select(c => Array.IndexOf(invalid, c) >= 0 || c == ' ' ? '_' : c)).Trim('_');
        return string.IsNullOrEmpty(sanitized) ? "General" : sanitized;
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
