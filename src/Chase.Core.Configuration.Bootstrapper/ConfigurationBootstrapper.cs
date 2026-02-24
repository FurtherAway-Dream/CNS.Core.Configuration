using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Result;
using Microsoft.Extensions.Logging;

namespace Chase.Core.Configuration.Bootstrapper;

/// <summary>
/// 配置模块引导器 — 初始化/关闭编排
/// </summary>
public sealed class ConfigurationBootstrapper : IConfigurationBootstrapper
{
    private readonly ILogger _logger;
    private readonly IConfigMigrator? _migrator;
    private readonly IBaseConfiguration _baseConfig;
    private readonly IRecipeConfiguration _recipeConfig;
    private readonly IValidationPipeline? _validationPipeline;
    private readonly IBackupService? _backupService;
    private readonly ConfigurationPathOptions _pathOptions;

    /// <summary>
    /// 初始化引导器
    /// </summary>
    public ConfigurationBootstrapper(
        IBaseConfiguration baseConfig,
        IRecipeConfiguration recipeConfig,
        ConfigurationPathOptions pathOptions,
        IConfigMigrator? migrator = null,
        IValidationPipeline? validationPipeline = null,
        IBackupService? backupService = null,
        ILogger<ConfigurationBootstrapper>? logger = null)
    {
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<ConfigurationBootstrapper>();
        _baseConfig = baseConfig;
        _recipeConfig = recipeConfig;
        _pathOptions = pathOptions;
        _migrator = migrator;
        _validationPipeline = validationPipeline;
        _backupService = backupService;
    }

    /// <inheritdoc />
    public async Task<RecordResult> InitializeAsync(CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation("配置模块初始化开始");

            // 1. 确保目录存在
            EnsureDirectories();

            // 2. 迁移
            if (_migrator != null)
            {
                if (_migrator.NeedsMigration(_baseConfig.FilePath))
                    await _migrator.MigrateAsync(_baseConfig.FilePath, ct).ConfigureAwait(false);
                if (_migrator.NeedsMigration(_recipeConfig.FilePath))
                    await _migrator.MigrateAsync(_recipeConfig.FilePath, ct).ConfigureAwait(false);
            }

            // 3. 加载 Base
            var baseResult = await _baseConfig.LoadAsync(ct).ConfigureAwait(false);
            if (!baseResult.IsSuccess)
                _logger.LogWarning("Base 配置加载失败: {Message}", baseResult.Message);

            // 4. 加载 Recipe
            var recipeResult = await _recipeConfig.LoadAsync(ct).ConfigureAwait(false);
            if (!recipeResult.IsSuccess)
                _logger.LogWarning("Recipe 配置加载失败: {Message}", recipeResult.Message);

            // 5. 验证
            if (_validationPipeline != null)
            {
                var allSections = _baseConfig.Sections.Concat(_recipeConfig.Sections).ToList();
                var results = _validationPipeline.ValidateAll(allSections);

                if (_validationPipeline.HasCritical(results))
                {
                    var criticals = results.Where(r => r.Severity == ValidationSeverity.Critical).ToList();
                    _logger.LogError("发现 {Count} 个严重验证错误，初始化中止", criticals.Count);
                    return RecordResult.CreateFailed($"严重验证错误: {criticals.Count} 个");
                }

                var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
                if (errors.Count > 0)
                    _logger.LogWarning("发现 {Count} 个验证错误", errors.Count);
            }

            // 6. 恢复 _working.json
            await TryRecoverWorkingFileAsync(ct).ConfigureAwait(false);

            _logger.LogInformation("配置模块初始化完成");
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "配置模块初始化失败");
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<RecordResult> ShutdownAsync(CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation("配置模块关闭开始");

            // 1. 保存 Base
            await _baseConfig.SaveAsync(ct).ConfigureAwait(false);

            // 2. 保存 Recipe
            await _recipeConfig.SaveAsync(ct).ConfigureAwait(false);

            // 3. 清理 _working.json
            var workingFile = _pathOptions.WorkingFile;
            if (File.Exists(workingFile))
                File.Delete(workingFile);

            // 4. 备份
            if (_backupService != null)
            {
                await _backupService.BackupAsync(_baseConfig.FilePath, ct).ConfigureAwait(false);
                await _backupService.BackupAsync(_recipeConfig.FilePath, ct).ConfigureAwait(false);
            }

            _logger.LogInformation("配置模块关闭完成");
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "配置模块关闭失败");
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    private void EnsureDirectories()
    {
        var dirs = new[]
        {
            _pathOptions.SystemPath,
            _pathOptions.BasePath,
            _pathOptions.RecipePath,
            _pathOptions.BackupPath,
            _pathOptions.HistoryPath,
        };

        foreach (var dir in dirs)
        {
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);
        }
    }

    private async Task TryRecoverWorkingFileAsync(CancellationToken ct)
    {
        var workingFile = _pathOptions.WorkingFile;
        if (!File.Exists(workingFile)) return;

        _logger.LogWarning("检测到 _working.json，尝试恢复");
        try
        {
            // 将 working 文件作为 Recipe 加载
            var result = await _recipeConfig.LoadAsync(ct).ConfigureAwait(false);
            if (result.IsSuccess)
            {
                _logger.LogInformation("_working.json 恢复成功");
                File.Delete(workingFile);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "_working.json 恢复失败，忽略");
        }
    }
}
