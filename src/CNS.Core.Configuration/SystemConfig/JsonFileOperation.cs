using System.Text.Json;
using System.Text.Json.Nodes;
using CNS.Core.Configuration;
using CNS.Core.Result;
using Microsoft.Extensions.Logging;

namespace CNS.Core.Configuration.SystemConfig;

/// <summary>
/// JSON 文件操作（System 层 section/key 模式）
/// </summary>
public sealed class JsonFileOperation : ISettingsFileOperation
{
    private readonly ILogger _logger;
    private readonly string _filePath;
    private readonly object _lock = new();
    private JsonObject _root;

    /// <summary>
    /// 初始化 JSON 文件操作
    /// </summary>
    public JsonFileOperation(string filePath, ILogger<JsonFileOperation>? logger = null)
    {
        _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<JsonFileOperation>();
        _root = new JsonObject();
    }

    /// <inheritdoc />
    public T? GetValue<T>(string section, string key, T? defaultValue = default)
    {
        lock (_lock)
        {
            if (_root[section] is not JsonObject sectionObj) return defaultValue;
            if (!sectionObj.TryGetPropertyValue(key, out var node) || node == null) return defaultValue;

            try
            {
                return node.Deserialize<T>();
            }
            catch
            {
                return defaultValue;
            }
        }
    }

    /// <inheritdoc />
    public void SetValue<T>(string section, string key, T value)
    {
        lock (_lock)
        {
            if (_root[section] is not JsonObject sectionObj)
            {
                sectionObj = new JsonObject();
                _root[section] = sectionObj;
            }

            sectionObj[key] = JsonSerializer.SerializeToNode(value);
        }
    }

    /// <inheritdoc />
    public bool RemoveKey(string section, string key)
    {
        lock (_lock)
        {
            if (_root[section] is not JsonObject sectionObj) return false;
            return sectionObj.Remove(key);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetKeys(string section)
    {
        lock (_lock)
        {
            if (_root[section] is not JsonObject sectionObj)
                return Array.Empty<string>();
            return sectionObj.Select(p => p.Key).ToList();
        }
    }

    /// <inheritdoc />
    public async Task<RecordResult> SaveAsync(CancellationToken ct = default)
    {
        try
        {
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string json;
            lock (_lock)
            {
                json = _root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
            }

            await FileHelper.WriteAllTextAsync(_filePath, json, ct).ConfigureAwait(false);
            _logger.LogDebug("系统配置已保存: {Path}", _filePath);
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "系统配置保存失败: {Path}", _filePath);
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<RecordResult> LoadAsync(CancellationToken ct = default)
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                _logger.LogDebug("系统配置文件不存在，使用默认值: {Path}", _filePath);
                return RecordResult.CreateSuccess();
            }

            var json = await FileHelper.ReadAllTextAsync(_filePath, ct).ConfigureAwait(false);
            var parsed = JsonNode.Parse(json);

            lock (_lock)
            {
                _root = parsed as JsonObject ?? new JsonObject();
            }

            _logger.LogDebug("系统配置已加载: {Path}", _filePath);
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "系统配置加载失败: {Path}", _filePath);
            return RecordResult.CreateFailed(ex.Message);
        }
    }
}
