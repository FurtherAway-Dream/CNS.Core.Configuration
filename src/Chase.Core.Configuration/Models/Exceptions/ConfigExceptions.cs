namespace Chase.Core.Configuration.Models.Exceptions;

/// <summary>配置锁定异常</summary>
public sealed class ConfigLockedException : InvalidOperationException
{
    public ConfigLockedException(string message) : base(message) { }
    public ConfigLockedException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>配置验证异常</summary>
public sealed class ConfigValidationException : InvalidOperationException
{
    public IReadOnlyList<ValidationResult> ValidationResults { get; }

    public ConfigValidationException(string message, IReadOnlyList<ValidationResult> results) : base(message)
    {
        ValidationResults = results;
    }
}

/// <summary>配置迁移异常</summary>
public sealed class ConfigMigrationException : InvalidOperationException
{
    public string? FromVersion { get; }
    public string? ToVersion { get; }

    public ConfigMigrationException(string message, string? fromVersion = null, string? toVersion = null) : base(message)
    {
        FromVersion = fromVersion;
        ToVersion = toVersion;
    }
}
