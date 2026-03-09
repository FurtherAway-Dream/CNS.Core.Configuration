using CNS.Core.Configuration.Abstractions;

namespace CNS.Core.Configuration.Base;

/// <summary>组合 Recipe 配置基类</summary>
/// <typeparam name="T">子项类型</typeparam>
public abstract class CompositeRecipeConfigureBase<T> : CompositeConfigureBase<T>, IRecipeConfigure
    where T : class, IConfigure
{
    /// <summary>默认构造函数</summary>
    protected CompositeRecipeConfigureBase() { }

    /// <summary>通过子项集合初始化（支持 DI 构造函数注入）</summary>
    /// <param name="items">子项集合</param>
    protected CompositeRecipeConfigureBase(IEnumerable<T> items) : base(items) { }
}
