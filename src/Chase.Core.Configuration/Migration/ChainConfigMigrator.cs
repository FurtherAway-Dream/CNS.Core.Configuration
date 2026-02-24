using System.Text.Json;
using System.Text.Json.Nodes;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Result;
using Microsoft.Extensions.Logging;

namespace Chase.Core.Configuration.Migration;

/// <summary>
/// 链式配置迁移器 — 在 JsonObject 层面操作（反序列化前）
/// </summary>
public sealed class ChainConfigMigrator : IConfigMigrator
{
    private readonly ILogger _logger;
    private readonly List<IConfigMigrationStep> _steps = new();

    /// <summary>
    /// 初始化链式配置迁移器
    /// </summary>
    public ChainConfigMigrator(ILogger<ChainConfigMigrator>? logger = null)
    {
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<ChainConfigMigrator>();
    }

    /// <summary>注册迁移步骤</summary>
    public void RegisterStep(IConfigMigrationStep step)
    {
        _steps.Add(step);
        _steps.Sort((a, b) => string.Compare(a.FromVersion, b.FromVersion, StringComparison.Ordinal));
    }

    /// <inheritdoc />
    public bool NeedsMigration(string filePath)
    {
        try
        {
            if (!File.Exists(filePath)) return false;

            var json = File.ReadAllText(filePath);
            var node = JsonNode.Parse(json);
            if (node == null) return false;

            var version = ExtractVersion(node);
            return !string.IsNullOrEmpty(version) && _steps.Any(s => s.FromVersion == version);
        }
        catch
        {
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<RecordResult> MigrateAsync(string filePath, CancellationToken ct = default)
    {
        try
        {
            if (!File.Exists(filePath))
                return RecordResult.CreateFailed($"文件不存在: {filePath}");

            var json = await FileHelper.ReadAllTextAsync(filePath, ct).ConfigureAwait(false);
            var node = JsonNode.Parse(json);
            if (node == null)
                return RecordResult.CreateFailed("JSON 解析失败");

            var version = ExtractVersion(node);
            if (string.IsNullOrEmpty(version))
                return RecordResult.CreateSuccess(); // 无版本信息，跳过

            var migrated = false;
            var currentVersion = version;

            while (true)
            {
                var step = _steps.FirstOrDefault(s => s.FromVersion == currentVersion);
                if (step == null) break;

                _logger.LogInformation("迁移 {From} → {To}: {File}", step.FromVersion, step.ToVersion, filePath);

                if (node is JsonObject obj)
                {
                    step.Migrate(obj);
                    currentVersion = step.ToVersion;
                    migrated = true;
                }
                else if (node is JsonArray arr)
                {
                    foreach (var item in arr)
                    {
                        if (item is JsonObject itemObj)
                            step.Migrate(itemObj);
                    }
                    currentVersion = step.ToVersion;
                    migrated = true;
                }
                else
                {
                    break;
                }
            }

            if (migrated)
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                var result = node.ToJsonString(options);
                await FileHelper.WriteAllTextAsync(filePath, result, ct).ConfigureAwait(false);
                _logger.LogInformation("迁移完成: {File}, {From} → {To}", filePath, version, currentVersion);
            }

            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "迁移失败: {File}", filePath);
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    private static string? ExtractVersion(JsonNode node)
    {
        if (node is JsonObject obj && obj.TryGetPropertyValue("Version", out var versionNode))
            return versionNode?.GetValue<string>();

        if (node is JsonArray arr && arr.Count > 0 && arr[0] is JsonObject firstObj)
        {
            if (firstObj.TryGetPropertyValue("Version", out var v))
                return v?.GetValue<string>();
        }

        return null;
    }
}
