using Chase.Core.Configuration.Models;
using Chase.Core.Result;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>中心序列化器</summary>
public interface IConfigureSerializer
{
    /// <summary>序列化所有配置节到文件</summary>
    Task<RecordResult<SerializationReport>> SerializeAllAsync(string filePath, IReadOnlyList<IConfigure> sections, CancellationToken ct = default);

    /// <summary>从文件反序列化所有配置节</summary>
    Task<RecordResult<DeserializationReport>> DeserializeAllAsync(string filePath, CancellationToken ct = default);

    /// <summary>序列化单个配置节</summary>
    Task<RecordResult> SerializeOneAsync(string filePath, IConfigure section, CancellationToken ct = default);

    /// <summary>反序列化单个配置节</summary>
    Task<RecordResult<IConfigure>> DeserializeOneAsync(string filePath, Type expectedType, CancellationToken ct = default);
}
