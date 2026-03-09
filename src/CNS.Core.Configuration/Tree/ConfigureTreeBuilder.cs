using CNS.Core.Configuration.Abstractions;

namespace CNS.Core.Configuration.Tree;

/// <summary>
/// 配置对象树构建器。
/// </summary>
public sealed class ConfigureTreeBuilder
{
    /// <summary>
    /// 从配置节集合构建树。
    /// </summary>
    public List<ConfigureTreeNode> Build(IReadOnlyList<IConfigure> sections)
    {
        return sections.Select(BuildNode).ToList();
    }

    private static ConfigureTreeNode BuildNode(IConfigure configure)
    {
        return new ConfigureTreeNode
        {
            DisplayName = string.IsNullOrWhiteSpace(configure.Name)
                ? configure.GetType().Name
                : configure.Name,
            Target = configure,
            Children = configure is ICompositeConfigure composite
                ? composite.GetItems()
                .Select(BuildNode)
                .ToList()
                : [],
        };
    }
}
