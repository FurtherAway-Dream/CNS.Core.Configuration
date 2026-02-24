namespace Chase.Core.Configuration.Abstractions;

/// <summary>可变容器接口</summary>
public interface IConfigureContainer : IConfigureQuery
{
    /// <summary>所有顶层配置节</summary>
    IReadOnlyList<IConfigure> Sections { get; }

    /// <summary>注册配置节</summary>
    void Register(IConfigure section);

    /// <summary>移除配置节</summary>
    bool Remove(Guid key);

    /// <summary>使类型缓存失效</summary>
    void InvalidateCache();
}
