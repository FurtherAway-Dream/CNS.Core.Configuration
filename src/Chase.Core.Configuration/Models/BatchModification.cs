namespace Chase.Core.Configuration.Models;

/// <summary>批量修改项</summary>
public sealed class BatchModification
{
    public required Guid SectionKey { get; init; }
    public required string PropertyName { get; init; }
    public required object? NewValue { get; init; }
}

/// <summary>配方批量操作</summary>
public sealed class RecipeBatchAction
{
    public required string RecipeId { get; init; }
    public required string Action { get; init; }
    public Dictionary<string, object?> Parameters { get; init; } = new();
}

/// <summary>批量操作结果</summary>
public sealed class BatchResult
{
    public bool Success { get; init; }
    public int SuccessCount { get; init; }
    public int FailureCount { get; init; }
    public int TotalCount { get; init; }
    public int SucceededCount { get; init; }
    public int FailedCount { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}

/// <summary>格式转换选项</summary>
public sealed class ConfigFormatOptions
{
    public bool IncludeMetadata { get; init; } = true;
    public bool PrettyPrint { get; init; } = true;
    public string? Encoding { get; init; }
}
