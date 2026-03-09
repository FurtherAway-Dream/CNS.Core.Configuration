namespace CNS.Core.Configuration.Models.Exceptions;

/// <summary>配置锁定异常</summary>
public sealed class ConfigLockedException : InvalidOperationException
{
    /// <summary>初始化 <see cref="ConfigLockedException"/> 实例</summary>
    /// <param name="message">异常消息</param>
    public ConfigLockedException(string message) : base(message) { }

    /// <summary>初始化 <see cref="ConfigLockedException"/> 实例</summary>
    /// <param name="message">异常消息</param>
    /// <param name="inner">内部异常</param>
    public ConfigLockedException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>配置验证异常</summary>
public sealed class ConfigValidationException : InvalidOperationException
{
    /// <summary>验证结果列表</summary>
    public IReadOnlyList<ValidationResult> ValidationResults { get; }

    /// <summary>初始化 <see cref="ConfigValidationException"/> 实例</summary>
    /// <param name="message">异常消息</param>
    /// <param name="results">验证结果列表</param>
    public ConfigValidationException(string message, IReadOnlyList<ValidationResult> results) : base(message)
    {
        ValidationResults = results;
    }
}

/// <summary>配置迁移异常</summary>
public sealed class ConfigMigrationException : InvalidOperationException
{
    /// <summary>迁移源版本</summary>
    public string? FromVersion { get; }

    /// <summary>迁移目标版本</summary>
    public string? ToVersion { get; }

    /// <summary>初始化 <see cref="ConfigMigrationException"/> 实例</summary>
    /// <param name="message">异常消息</param>
    /// <param name="fromVersion">迁移源版本</param>
    /// <param name="toVersion">迁移目标版本</param>
    public ConfigMigrationException(string message, string? fromVersion = null, string? toVersion = null) : base(message)
    {
        FromVersion = fromVersion;
        ToVersion = toVersion;
    }
}
