using System.Text.Json;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Result;
using Microsoft.Extensions.Logging;

namespace CNS.Core.Configuration.Serialization;

/// <summary>
/// 中心序列化器实现
/// </summary>
public sealed class ConfigureSerializer : IConfigureSerializer
{
    private readonly ILogger _logger;
    private readonly ConfigureJsonConverter _converter;
    private readonly JsonSerializerOptions _options;

    /// <summary>
    /// 初始化序列化器
    /// </summary>
    public ConfigureSerializer(ILogger<ConfigureSerializer>? logger = null)
    {
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<ConfigureSerializer>();
        _converter = new ConfigureJsonConverter();
        _options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = null,
        };
        _options.Converters.Add(_converter);
    }

    /// <summary>注册已知类型</summary>
    public void RegisterType(Type type) => _converter.RegisterType(type);

    /// <summary>注册多个已知类型</summary>
    public void RegisterTypes(IEnumerable<Type> types) => _converter.RegisterTypes(types);

    /// <inheritdoc />
    public async Task<RecordResult<SerializationReport>> SerializeAllAsync(
        string filePath, IReadOnlyList<IConfigure> sections, CancellationToken ct = default)
    {
        try
        {
            var dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var wrapper = new SectionsWrapper { Sections = sections.ToList() };
            var json = JsonSerializer.Serialize(wrapper.Sections, _options);

            await FileHelper.WriteAllTextAsync(filePath, json, ct).ConfigureAwait(false);

            var report = new SerializationReport
            {
                Success = true,
                SectionCount = sections.Count,
                FilePath = filePath,
                FileSize = new FileInfo(filePath).Length,
            };

            _logger.LogInformation("序列化完成: {FilePath}, {Count} 个配置节", filePath, sections.Count);
            ConfigureJsonConverter.ClearThreadState();
            return RecordResult<SerializationReport>.CreateSuccess(report);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "序列化失败: {FilePath}", filePath);
            ConfigureJsonConverter.ClearThreadState();
            return RecordResult<SerializationReport>.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<RecordResult<DeserializationReport>> DeserializeAllAsync(
        string filePath, CancellationToken ct = default)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return RecordResult<DeserializationReport>.CreateFailed($"文件不存在: {filePath}");
            }

            var json = await FileHelper.ReadAllTextAsync(filePath, ct).ConfigureAwait(false);
            ConfigureJsonConverter.BeginDeserialization();
            var rawSections = JsonSerializer.Deserialize<List<IConfigure?>>(json, _options) ?? new List<IConfigure?>();
            var (warnings, skipped) = ConfigureJsonConverter.EndDeserialization();

            var sections = rawSections.Where(s => s != null).Cast<IConfigure>().ToList();

            var report = new DeserializationReport
            {
                Success = true,
                Sections = sections,
                Warnings = warnings,
                Errors = new List<DeserializationError>(),
                SkippedSections = skipped,
            };

            if (warnings.Count > 0)
            {
                foreach (var w in warnings)
                    _logger.LogWarning("反序列化警告: {Message}", w.Message);
            }

            _logger.LogInformation("反序列化完成: {FilePath}, {Count} 个配置节, {Skipped} 节跳过, {Warnings} 个警告",
                filePath, sections.Count, skipped, warnings.Count);
            ConfigureJsonConverter.ClearThreadState();
            return RecordResult<DeserializationReport>.CreateSuccess(report);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "反序列化失败: {FilePath}", filePath);
            ConfigureJsonConverter.ClearThreadState();
            return RecordResult<DeserializationReport>.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<RecordResult> SerializeOneAsync(
        string filePath, IConfigure section, CancellationToken ct = default)
    {
        var result = await SerializeAllAsync(filePath, new[] { section }, ct).ConfigureAwait(false);
        return result.IsSuccess ? RecordResult.CreateSuccess() : RecordResult.CreateFailed(result.Message);
    }

    /// <inheritdoc />
    public async Task<RecordResult<IConfigure>> DeserializeOneAsync(
        string filePath, Type expectedType, CancellationToken ct = default)
    {
        var result = await DeserializeAllAsync(filePath, ct).ConfigureAwait(false);
        if (!result.IsSuccess)
            return RecordResult<IConfigure>.CreateFailed(result.Message);

        var report = result.Content!;
        var section = report.Sections.FirstOrDefault(s => expectedType.IsInstanceOfType(s));
        if (section == null)
            return RecordResult<IConfigure>.CreateFailed($"未找到类型 {expectedType.Name} 的配置节");

        return RecordResult<IConfigure>.CreateSuccess(section);
    }

    private sealed class SectionsWrapper
    {
        public List<IConfigure> Sections { get; set; } = new();
    }
}
