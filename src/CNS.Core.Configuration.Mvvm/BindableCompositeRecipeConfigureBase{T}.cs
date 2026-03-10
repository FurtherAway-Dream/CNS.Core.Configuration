using CNS.Core.Configuration.Abstractions;
using System.Collections.Generic;

namespace CNS.Core.Configuration.Mvvm;

/// <summary>可绑定组合 Recipe 配置基类</summary>
public abstract class BindableCompositeRecipeConfigureBase<T> : BindableCompositeConfigureBase<T>, IRecipeConfigure
    where T : class, IConfigure {

    /// <summary>初始化可绑定组合 Recipe 配置（无子项）</summary>
    protected BindableCompositeRecipeConfigureBase() { }

    /// <summary>初始化可绑定组合 Recipe 配置并添加初始子项</summary>
    protected BindableCompositeRecipeConfigureBase(IEnumerable<T> items) : base(items) { }
}
