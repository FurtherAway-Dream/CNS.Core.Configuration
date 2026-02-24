using Chase.Core.Configuration.Abstractions;

namespace Chase.Core.Configuration.Models;

/// <summary>反序列化报告</summary>
public sealed class DeserializationReport
{
    public bool Success { get; init; }
    public IReadOnlyList<IConfigure> Sections { get; init; } = Array.Empty<IConfigure>();
    public IReadOnlyList<DeserializationWarning> Warnings { get; init; } = Array.Empty<DeserializationWarning>();
    public IReadOnlyList<DeserializationError> Errors { get; init; } = Array.Empty<DeserializationError>();
    public int SkippedSections { get; init; }
}

/// <summary>反序列化警告</summary>
public sealed class DeserializationWarning
{
    public required string Message { get; init; }
    public string? TypeName { get; init; }
    public string? PropertyName { get; init; }
}

/// <summary>反序列化错误</summary>
public sealed class DeserializationError
{
    public required string Message { get; init; }
    public string? TypeName { get; init; }
    public Exception? Exception { get; init; }
}

/// <summary>序列化报告</summary>
public sealed class SerializationReport
{
    public bool Success { get; init; }
    public int SectionCount { get; init; }
    public long BytesWritten { get; init; }
    public string? FilePath { get; init; }
    public long FileSize { get; init; }
}
