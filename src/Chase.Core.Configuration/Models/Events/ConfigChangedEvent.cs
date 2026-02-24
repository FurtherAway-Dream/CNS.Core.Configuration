namespace Chase.Core.Configuration.Models.Events;

/// <summary>配置变更事件</summary>
public sealed record ConfigChangedEvent(Guid SectionKey, string SectionName, string PropertyName, object? OldValue, object? NewValue, DateTime Timestamp);

/// <summary>批量变更事件</summary>
public sealed record BatchChangedEvent(IReadOnlyList<PropertyChangedConfigEvent> Changes, DateTime Timestamp);

/// <summary>属性变更配置事件</summary>
public sealed record PropertyChangedConfigEvent(Guid SectionKey, string SectionName, string PropertyName, object? OldValue, object? NewValue);

/// <summary>配方切换事件</summary>
public sealed record RecipeSwitchedEvent(string PreviousRecipeId, string CurrentRecipeId, DateTime Timestamp);

/// <summary>SECS 参数变更事件</summary>
public sealed record ParameterChangedEvent(long SecsId, string Kind, object? OldValue, object? NewValue);
