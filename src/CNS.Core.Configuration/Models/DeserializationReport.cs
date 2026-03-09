using CNS.Core.Configuration.Abstractions;

namespace CNS.Core.Configuration.Models;

/// <summary>反序列化报告</summary>
public sealed class DeserializationReport
{
    /// <summary>是否反序列化成功</summary>
    public bool Success { get; init; }

    /// <summary>已成功反序列化的配置节列表</summary>
    public IReadOnlyList<IConfigure> Sections { get; init; } = Array.Empty<IConfigure>();

    /// <summary>反序列化警告列表</summary>
    public IReadOnlyList<DeserializationWarning> Warnings { get; init; } = Array.Empty<DeserializationWarning>();

    /// <summary>反序列化错误列表</summary>
    public IReadOnlyList<DeserializationError> Errors { get; init; } = Array.Empty<DeserializationError>();

    /// <summary>跳过的配置节数量</summary>
    public int SkippedSections { get; init; }
}

/// <summary>反序列化警告</summary>
public sealed class DeserializationWarning
{
    /// <summary>警告消息</summary>
    public required string Message { get; init; }

    /// <summary>相关类型名称</summary>
    public string? TypeName { get; init; }

    /// <summary>相关属性名称</summary>
    public string? PropertyName { get; init; }
}

/// <summary>反序列化错误</summary>
public sealed class DeserializationError
{
    /// <summary>错误消息</summary>
    public required string Message { get; init; }

    /// <summary>相关类型名称</summary>
    public string? TypeName { get; init; }

    /// <summary>关联异常</summary>
    public Exception? Exception { get; init; }
}

/// <summary>序列化报告</summary>
public sealed class SerializationReport
{
    /// <summary>是否序列化成功</summary>
    public bool Success { get; init; }

    /// <summary>序列化的配置节数量</summary>
    public int SectionCount { get; init; }

    /// <summary>写入的字节数</summary>
    public long BytesWritten { get; init; }

    /// <summary>目标文件路径</summary>
    public string? FilePath { get; init; }

    /// <summary>文件大小（字节）</summary>
    public long FileSize { get; init; }
}
