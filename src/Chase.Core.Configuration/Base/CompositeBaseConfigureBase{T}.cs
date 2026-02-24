using Chase.Core.Configuration.Abstractions;

namespace Chase.Core.Configuration.Base;

/// <summary>组合 Base 配置基类</summary>
/// <typeparam name="T">子项类型</typeparam>
public abstract class CompositeBaseConfigureBase<T> : CompositeConfigureBase<T>, IBaseConfigure
    where T : class, IConfigure { }
