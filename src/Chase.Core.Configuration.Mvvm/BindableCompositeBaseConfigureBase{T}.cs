using Chase.Core.Configuration.Abstractions;

namespace Chase.Core.Configuration.Mvvm;

/// <summary>可绑定组合 Base 配置基类</summary>
public abstract class BindableCompositeBaseConfigureBase<T> : BindableCompositeConfigureBase<T>, IBaseConfigure
    where T : class, IConfigure { }
