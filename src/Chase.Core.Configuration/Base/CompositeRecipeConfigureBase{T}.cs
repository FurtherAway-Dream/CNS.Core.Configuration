using Chase.Core.Configuration.Abstractions;

namespace Chase.Core.Configuration.Base;

/// <summary>组合 Recipe 配置基类</summary>
/// <typeparam name="T">子项类型</typeparam>
public abstract class CompositeRecipeConfigureBase<T> : CompositeConfigureBase<T>, IRecipeConfigure
    where T : class, IConfigure { }
