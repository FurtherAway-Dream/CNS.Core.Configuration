namespace Chase.Core.Configuration.Models;

/// <summary>验证结果</summary>
public sealed class ValidationResult
{
    /// <summary>严重级别</summary>
    public required ValidationSeverity Severity { get; init; }

    /// <summary>消息</summary>
    public required string Message { get; init; }

    /// <summary>属性名</summary>
    public string? PropertyName { get; init; }

    /// <summary>配置节名称</summary>
    public string? SectionName { get; init; }

    /// <summary>配置节 Key</summary>
    public Guid? SectionKey { get; init; }
}

/// <summary>验证严重级别</summary>
public enum ValidationSeverity
{
    /// <summary>警告</summary>
    Warning,
    /// <summary>错误</summary>
    Error,
    /// <summary>严重</summary>
    Critical
}
