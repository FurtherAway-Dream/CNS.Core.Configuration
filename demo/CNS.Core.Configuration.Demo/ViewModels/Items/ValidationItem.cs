using CNS.Core.Configuration.Models;

namespace CNS.Core.Configuration.Demo.ViewModels.Items;

/// <summary>
/// ValidationResult 的 UI 展示包装
/// </summary>
public sealed class ValidationItem
{
    /// <summary>严重级别</summary>
    public string Severity { get; init; } = string.Empty;

    /// <summary>消息</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>属性名</summary>
    public string PropertyName { get; init; } = string.Empty;

    /// <summary>配置节名称</summary>
    public string SectionName { get; init; } = string.Empty;

    /// <summary>从 ValidationResult 创建</summary>
    public static ValidationItem FromResult(ValidationResult result) => new()
    {
        Severity = result.Severity.ToString(),
        Message = result.Message,
        PropertyName = result.PropertyName ?? string.Empty,
        SectionName = result.SectionName ?? string.Empty,
    };
}
