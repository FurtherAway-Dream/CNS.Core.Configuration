using CNS.Core.Configuration.Abstractions;

namespace CNS.Core.Configuration.Mvvm;

/// <summary>可绑定组合 Recipe 配置基类</summary>
public abstract class BindableCompositeRecipeConfigureBase<T> : BindableCompositeConfigureBase<T>, IRecipeConfigure
    where T : class, IConfigure { }
