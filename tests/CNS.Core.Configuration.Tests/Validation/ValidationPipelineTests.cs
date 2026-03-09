using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Tests.TestHelpers;
using CNS.Core.Configuration.Validation;
using FluentAssertions;
using Xunit;

namespace CNS.Core.Configuration.Tests.Validation;

/// <summary>
/// ValidationPipeline 单元测试
/// </summary>
public sealed class ValidationPipelineTests
{
    /// <summary>验证应调用 ISelfValidatable 接口</summary>
    [Fact]
    public void Validate_ShouldCallISelfValidatable()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var config = new TestConfigure { Speed = 1500 }; // Invalid

        // Act
        var results = pipeline.Validate(config);

        // Assert
        results.Should().HaveCount(1);
        results[0].Severity.Should().Be(ValidationSeverity.Error);
    }

    /// <summary>配置有效时验证应返回空结果</summary>
    [Fact]
    public void Validate_ShouldReturnEmpty_WhenValid()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var config = new TestConfigure { Speed = 100 };

        // Act
        var results = pipeline.Validate(config);

        // Assert
        results.Should().BeEmpty();
    }

    /// <summary>验证应调用外部验证器</summary>
    [Fact]
    public void Validate_ShouldCallExternalValidator()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var validator = new TestConfigureValidator();
        pipeline.RegisterValidator(validator);

        var config = new TestConfigure { Speed = 100, Description = string.Empty };

        // Act
        var results = pipeline.Validate(config);

        // Assert
        results.Should().HaveCount(1);
        results[0].Message.Should().Contain("Description");
    }

    /// <summary>验证应合并自身验证和外部验证的结果</summary>
    [Fact]
    public void Validate_ShouldCombineSelfAndExternalValidation()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var validator = new TestConfigureValidator();
        pipeline.RegisterValidator(validator);

        var config = new TestConfigure
        {
            Speed = 1500,        // Invalid (self-validation)
            Description = string.Empty  // Invalid (external validator)
        };

        // Act
        var results = pipeline.Validate(config);

        // Assert
        results.Should().HaveCount(2);
    }

    /// <summary>ValidateAll 应验证所有配置节</summary>
    [Fact]
    public void ValidateAll_ShouldValidateAllSections()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var sections = new List<IConfigure>
        {
            new TestConfigure { Speed = 1500 },  // Invalid
            new TestConfigure { Speed = 100 },   // Valid
            new TestConfigure { Speed = -10 }    // Invalid
        };

        // Act
        var results = pipeline.ValidateAll(sections);

        // Assert
        results.Should().HaveCount(2);
    }

    /// <summary>所有配置节有效时 ValidateAll 应返回空结果</summary>
    [Fact]
    public void ValidateAll_ShouldReturnEmpty_WhenAllValid()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var sections = new List<IConfigure>
        {
            new TestConfigure { Speed = 100 },
            new TestConfigure { Speed = 200 }
        };

        // Act
        var results = pipeline.ValidateAll(sections);

        // Assert
        results.Should().BeEmpty();
    }

    /// <summary>ValidateAll 应处理空列表</summary>
    [Fact]
    public void ValidateAll_ShouldHandleEmptyList()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var sections = new List<IConfigure>();

        // Act
        var results = pipeline.ValidateAll(sections);

        // Assert
        results.Should().BeEmpty();
    }

    /// <summary>存在 Critical 级别结果时 HasCritical 应返回 true</summary>
    [Fact]
    public void HasCritical_ShouldReturnTrue_WhenCriticalExists()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var results = new List<ValidationResult>
        {
            new ValidationResult
            {
                Severity = ValidationSeverity.Critical,
                Message = "Critical error"
            }
        };

        // Act
        var hasCritical = pipeline.HasCritical(results);

        // Assert
        hasCritical.Should().BeTrue();
    }

    /// <summary>无 Critical 级别结果时 HasCritical 应返回 false</summary>
    [Fact]
    public void HasCritical_ShouldReturnFalse_WhenNoCritical()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var results = new List<ValidationResult>
        {
            new ValidationResult
            {
                Severity = ValidationSeverity.Error,
                Message = "Error"
            }
        };

        // Act
        var hasCritical = pipeline.HasCritical(results);

        // Assert
        hasCritical.Should().BeFalse();
    }

    /// <summary>存在 Error 级别结果时 HasError 应返回 true</summary>
    [Fact]
    public void HasError_ShouldReturnTrue_WhenErrorExists()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var results = new List<ValidationResult>
        {
            new ValidationResult
            {
                Severity = ValidationSeverity.Error,
                Message = "Error"
            }
        };

        // Act
        var hasError = pipeline.HasError(results);

        // Assert
        hasError.Should().BeTrue();
    }

    /// <summary>无 Error 级别结果时 HasError 应返回 false</summary>
    [Fact]
    public void HasError_ShouldReturnFalse_WhenNoError()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var results = new List<ValidationResult>
        {
            new ValidationResult
            {
                Severity = ValidationSeverity.Warning,
                Message = "Warning"
            }
        };

        // Act
        var hasError = pipeline.HasError(results);

        // Assert
        hasError.Should().BeFalse();
    }

    /// <summary>结果为空时 HasError 应返回 false</summary>
    [Fact]
    public void HasError_ShouldReturnFalse_WhenEmpty()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var results = new List<ValidationResult>();

        // Act
        var hasError = pipeline.HasError(results);

        // Assert
        hasError.Should().BeFalse();
    }

    /// <summary>注册验证器应允许注册多个验证器</summary>
    [Fact]
    public void RegisterValidator_ShouldAllowMultipleValidators()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var validator1 = new TestConfigureValidator();
        var validator2 = new AnotherTestConfigureValidator();

        pipeline.RegisterValidator(validator1);
        pipeline.RegisterValidator(validator2);

        var config = new TestConfigure
        {
            Speed = 100,
            Description = string.Empty,
            Temperature = -10.0  // Invalid for second validator, but within ParameterRange [-40, 120]
        };

        // Act
        var results = pipeline.Validate(config);

        // Assert
        results.Should().HaveCount(2);
    }

    /// <summary>验证应仅应用匹配类型的验证器</summary>
    [Fact]
    public void Validate_ShouldOnlyApplyMatchingValidators()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var validator = new TestConfigureValidator();
        pipeline.RegisterValidator(validator);

        var composite = new TestCompositeConfigure();

        // Act
        var results = pipeline.Validate(composite);

        // Assert
        results.Should().BeEmpty("验证器不应用于不匹配的类型");
    }

    /// <summary>ValidateAll 应验证组合配置的子项</summary>
    [Fact]
    public void ValidateAll_ShouldValidateCompositeChildren()
    {
        // Arrange
        var pipeline = new ValidationPipeline();
        var composite = new TestCompositeConfigure();
        composite.Add(new TestConfigure { Speed = 1500 }); // Invalid

        var sections = new List<IConfigure> { composite };

        // Act
        var results = pipeline.ValidateAll(sections);

        // Assert
        results.Should().HaveCount(1);
    }

    // 测试辅助验证器
    private sealed class TestConfigureValidator : IConfigureValidator<TestConfigure>
    {
        public IReadOnlyList<ValidationResult> Validate(TestConfigure section)
        {
            var results = new List<ValidationResult>();

            if (string.IsNullOrEmpty(section.Description))
            {
                results.Add(new ValidationResult
                {
                    Severity = ValidationSeverity.Warning,
                    Message = "Description should not be empty",
                    PropertyName = nameof(TestConfigure.Description),
                    SectionName = section.Name,
                    SectionKey = section.Key
                });
            }

            return results;
        }
    }

    private sealed class AnotherTestConfigureValidator : IConfigureValidator<TestConfigure>
    {
        public IReadOnlyList<ValidationResult> Validate(TestConfigure section)
        {
            var results = new List<ValidationResult>();

            if (section.Temperature < 0)
            {
                results.Add(new ValidationResult
                {
                    Severity = ValidationSeverity.Error,
                    Message = "Temperature should not be negative",
                    PropertyName = nameof(TestConfigure.Temperature),
                    SectionName = section.Name,
                    SectionKey = section.Key
                });
            }

            return results;
        }
    }
}
