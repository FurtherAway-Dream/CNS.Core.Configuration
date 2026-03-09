using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.SystemConfig;
using CNS.Core.Result;
using Microsoft.Extensions.Logging;

namespace CNS.Core.Configuration.Bootstrapper;

/// <summary>
/// 配置模块引导器 — 三级配置集中初始化/关闭/按需保存加载
/// </summary>
public sealed class ConfigurationBootstrapper : IConfigurationBootstrapper
{
    private readonly ILogger _logger;
    private readonly IConfigMigrator? _migrator;
    private readonly IBaseConfiguration _baseConfig;
    private readonly IRecipeConfiguration _recipeConfig;
    private readonly ISettingsFileOperation? _systemFileOp;
    private readonly IValidationPipeline? _validationPipeline;
    private readonly IBackupService? _backupService;
    private readonly IConfigureContainer? _configureContainer;
    private readonly ConfigurationPathOptions _pathOptions;

    /// <summary>
    /// 初始化引导器
    /// </summary>
    public ConfigurationBootstrapper(
        IBaseConfiguration baseConfig,
        IRecipeConfiguration recipeConfig,
        ConfigurationPathOptions pathOptions,
        ISettingsFileOperation? systemFileOp = null,
        IConfigMigrator? migrator = null,
        IValidationPipeline? validationPipeline = null,
        IBackupService? backupService = null,
        IConfigureContainer? configureContainer = null,
        ILogger<ConfigurationBootstrapper>? logger = null)
    {
        _logger = logger
            ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance
                .CreateLogger<ConfigurationBootstrapper>();
        _baseConfig = baseConfig;
        _recipeConfig = recipeConfig;
        _pathOptions = pathOptions;
        _systemFileOp = systemFileOp;
        _migrator = migrator;
        _validationPipeline = validationPipeline;
        _backupService = backupService;
        _configureContainer = configureContainer;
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

            // 3. 加载 System
            if (_systemFileOp != null)
            {
                var sysResult = await _systemFileOp.LoadAsync(ct).ConfigureAwait(false);
                if (!sysResult.IsSuccess)
                    _logger.LogWarning("System 配置加载失败: {Message}", sysResult.Message);
            }

            // 4. 从 DI 容器同步配置节到 Store
            SyncStoresFromContainer();

            // 5. 加载 Base
            var baseResult = await _baseConfig.LoadAsync(ct).ConfigureAwait(false);
            if (!baseResult.IsSuccess)
                _logger.LogWarning("Base 配置加载失败: {Message}", baseResult.Message);

            // 6. 加载 Recipe
            var recipeResult = await _recipeConfig.LoadAsync(ct).ConfigureAwait(false);
            if (!recipeResult.IsSuccess)
                _logger.LogWarning("Recipe 配置加载失败: {Message}", recipeResult.Message);

            // 7. 验证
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

            // 8. 恢复 _working.json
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

            // 1. 保存 System
            if (_systemFileOp != null)
                await _systemFileOp.SaveAsync(ct).ConfigureAwait(false);

            SyncStoresFromContainer();

            // 2. 保存 Base
            await _baseConfig.SaveAsync(ct).ConfigureAwait(false);

            // 3. 保存 Recipe
            await _recipeConfig.SaveAsync(ct).ConfigureAwait(false);

            // 4. 清理 _working.json
            var workingFile = _pathOptions.WorkingFile;
            if (File.Exists(workingFile))
                File.Delete(workingFile);

            // 5. 备份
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

    /// <inheritdoc />
    public async Task<RecordResult> SaveAllAsync(CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation("按需保存所有配置开始");

            // 1. 保存 System
            if (_systemFileOp != null)
            {
                var sysResult = await _systemFileOp.SaveAsync(ct).ConfigureAwait(false);
                if (!sysResult.IsSuccess)
                    _logger.LogWarning("System 配置保存失败: {Message}", sysResult.Message);
            }

            SyncStoresFromContainer();

            // 2. 保存 Base
            var baseResult = await _baseConfig.SaveAsync(ct).ConfigureAwait(false);
            if (!baseResult.IsSuccess)
                _logger.LogWarning("Base 配置保存失败: {Message}", baseResult.Message);

            // 3. 保存 Recipe
            var recipeResult = await _recipeConfig.SaveAsync(ct).ConfigureAwait(false);
            if (!recipeResult.IsSuccess)
                _logger.LogWarning("Recipe 配置保存失败: {Message}", recipeResult.Message);

            // 4. 备份
            if (_backupService != null)
            {
                await _backupService.BackupAsync(_baseConfig.FilePath, ct).ConfigureAwait(false);
                await _backupService.BackupAsync(_recipeConfig.FilePath, ct).ConfigureAwait(false);
            }

            _logger.LogInformation("按需保存所有配置完成");
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "按需保存所有配置失败");
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<RecordResult> LoadAllAsync(CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation("按需加载所有配置开始");

            // 1. 加载 System
            if (_systemFileOp != null)
            {
                var sysResult = await _systemFileOp.LoadAsync(ct).ConfigureAwait(false);
                if (!sysResult.IsSuccess)
                    _logger.LogWarning("System 配置加载失败: {Message}", sysResult.Message);
            }

            // 2. 加载 Base
            var baseResult = await _baseConfig.LoadAsync(ct).ConfigureAwait(false);
            if (!baseResult.IsSuccess)
                _logger.LogWarning("Base 配置加载失败: {Message}", baseResult.Message);

            // 3. 加载 Recipe
            var recipeResult = await _recipeConfig.LoadAsync(ct).ConfigureAwait(false);
            if (!recipeResult.IsSuccess)
                _logger.LogWarning("Recipe 配置加载失败: {Message}", recipeResult.Message);

            _logger.LogInformation("按需加载所有配置完成");
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "按需加载所有配置失败");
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

    private void SyncStoresFromContainer()
    {
        if (_configureContainer == null)
            return;

        var allSections = _configureContainer.Sections.ToList();

        // 收集所有 Composite 已包含的子项 Key，避免子项被重复注册到顶层
        var childKeys = new HashSet<Guid>();
        foreach (var composite in allSections.OfType<ICompositeConfigure>())
            CollectChildKeysRecursive(composite, childKeys);

        foreach (var section in allSections.Where(s => s is IBaseConfigure && !childKeys.Contains(s.Key)))
            _baseConfig.Register(section);

        foreach (var section in allSections.Where(s => s is IRecipeConfigure && !childKeys.Contains(s.Key)))
            _recipeConfig.Register(section);
    }

    private static void CollectChildKeysRecursive(ICompositeConfigure composite, HashSet<Guid> keys)
    {
        foreach (var child in composite.GetItems())
        {
            keys.Add(child.Key);
            if (child is ICompositeConfigure nested)
                CollectChildKeysRecursive(nested, keys);
        }
    }
}
