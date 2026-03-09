namespace CNS.Core.Configuration.Models;

/// <summary>批量修改项</summary>
public sealed class BatchModification
{
    /// <summary>目标配置节键</summary>
    public required Guid SectionKey { get; init; }

    /// <summary>要修改的属性名称</summary>
    public required string PropertyName { get; init; }

    /// <summary>新值</summary>
    public required object? NewValue { get; init; }
}

/// <summary>配方批量操作</summary>
public sealed class RecipeBatchAction
{
    /// <summary>配方 ID</summary>
    public required string RecipeId { get; init; }

    /// <summary>操作名称</summary>
    public required string Action { get; init; }

    /// <summary>操作参数字典</summary>
    public Dictionary<string, object?> Parameters { get; init; } = new();
}

/// <summary>批量操作结果</summary>
public sealed class BatchResult
{
    /// <summary>是否全部成功</summary>
    public bool Success { get; init; }

    /// <summary>成功数量</summary>
    public int SuccessCount { get; init; }

    /// <summary>失败数量</summary>
    public int FailureCount { get; init; }

    /// <summary>总数量</summary>
    public int TotalCount { get; init; }

    /// <summary>已成功数量（同 SuccessCount，兼容旧接口）</summary>
    public int SucceededCount { get; init; }

    /// <summary>已失败数量（同 FailureCount，兼容旧接口）</summary>
    public int FailedCount { get; init; }

    /// <summary>错误信息列表</summary>
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}

/// <summary>格式转换选项</summary>
public sealed class ConfigFormatOptions
{
    /// <summary>是否包含元数据，默认 true</summary>
    public bool IncludeMetadata { get; init; } = true;

    /// <summary>是否格式化输出，默认 true</summary>
    public bool PrettyPrint { get; init; } = true;

    /// <summary>编码名称（如 UTF-8），为 null 时使用默认编码</summary>
    public string? Encoding { get; init; }
}
