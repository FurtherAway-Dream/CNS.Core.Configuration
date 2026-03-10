namespace CNS.Core.Configuration.Models.Attributes;

/// <summary>集合映射策略</summary>
public enum CollectionMapStrategy
{
    /// <summary>不映射</summary>
    None,
    /// <summary>数量相同时按索引</summary>
    ByIndexIfSameCount,
    /// <summary>按索引，数量不同则整体替换</summary>
    ByIndexOrReplace,
    /// <summary>按 MatchKey 匹配</summary>
    ByMatchKey,
    /// <summary>匹配 + 新增未匹配项</summary>
    ByMatchKeyWithAdd,
    /// <summary>整体替换</summary>
    Replace
}

/// <summary>集合映射特性</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property)]
public sealed class CollectionMapAttribute : Attribute
{
    /// <summary>集合映射策略</summary>
    public CollectionMapStrategy Strategy { get; }

    /// <summary>用于 ByMatchKey 策略的匹配键属性名</summary>
    public string? MatchKeyProperty { get; set; }

    /// <summary>初始化 CollectionMapAttribute</summary>
    /// <param name="strategy">集合映射策略</param>
    public CollectionMapAttribute(CollectionMapStrategy strategy)
    {
        Strategy = strategy;
    }
}
