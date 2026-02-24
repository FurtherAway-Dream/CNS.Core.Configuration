using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Microsoft.Extensions.Logging;

namespace Chase.Core.Configuration.Validation;

/// <summary>
/// 验证管线实现
/// </summary>
public sealed class ValidationPipeline : IValidationPipeline
{
    private readonly ILogger _logger;
    private readonly List<object> _validators = new();

    /// <summary>
    /// 初始化验证管线
    /// </summary>
    public ValidationPipeline(ILogger<ValidationPipeline>? logger = null)
    {
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<ValidationPipeline>();
    }

    /// <summary>注册验证器</summary>
    public void RegisterValidator<T>(IConfigureValidator<T> validator) where T : class, IConfigure
    {
        _validators.Add(validator);
    }

    /// <inheritdoc />
    public IReadOnlyList<ValidationResult> Validate(IConfigure section)
    {
        var results = new List<ValidationResult>();

        // 自验证
        if (section is ISelfValidatable validatable)
        {
            results.AddRange(validatable.Validate());
        }

        // 外部验证器
        foreach (var validator in _validators)
        {
            var validatorType = validator.GetType();
            var interfaces = validatorType.GetInterfaces();
            foreach (var iface in interfaces)
            {
                if (iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(IConfigureValidator<>))
                {
                    var targetType = iface.GetGenericArguments()[0];
                    if (targetType.IsInstanceOfType(section))
                    {
                        var method = iface.GetMethod("Validate");
                        if (method != null)
                        {
                            var validatorResults = (IReadOnlyList<ValidationResult>)method.Invoke(validator, new object[] { section })!;
                            results.AddRange(validatorResults);
                        }
                    }
                }
            }
        }

        return results;
    }

    /// <inheritdoc />
    public IReadOnlyList<ValidationResult> ValidateAll(IReadOnlyList<IConfigure> sections)
    {
        var results = new List<ValidationResult>();
        foreach (var section in sections)
        {
            results.AddRange(Validate(section));
        }
        return results;
    }

    /// <inheritdoc />
    public bool HasCritical(IReadOnlyList<ValidationResult> results)
        => results.Any(r => r.Severity == ValidationSeverity.Critical);

    /// <inheritdoc />
    public bool HasError(IReadOnlyList<ValidationResult> results)
        => results.Any(r => r.Severity == ValidationSeverity.Error);
}
