using CNS.Core.Configuration.Abstractions;

namespace CNS.Core.Configuration.Tree;

/// <summary>
/// 配置对象树节点。
/// </summary>
public sealed class ConfigureTreeNode
{
    /// <summary>展示名称。</summary>
    public required string DisplayName { get; init; }

    /// <summary>配置对象引用。</summary>
    public required IConfigure Target { get; init; }

    /// <summary>子节点。</summary>
    public List<ConfigureTreeNode> Children { get; init; } = [];
}
