using Chase.Core.Configuration.Models;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>验证管线</summary>
public interface IValidationPipeline
{
    /// <summary>验证单个配置节</summary>
    IReadOnlyList<ValidationResult> Validate(IConfigure section);

    /// <summary>验证所有配置节</summary>
    IReadOnlyList<ValidationResult> ValidateAll(IReadOnlyList<IConfigure> sections);

    /// <summary>是否包含 Critical 级别</summary>
    bool HasCritical(IReadOnlyList<ValidationResult> results);

    /// <summary>是否包含 Error 级别</summary>
    bool HasError(IReadOnlyList<ValidationResult> results);
}

/// <summary>类型化验证器</summary>
public interface IConfigureValidator<in T> where T : class, IConfigure
{
    /// <summary>验证</summary>
    IReadOnlyList<ValidationResult> Validate(T section);
}
