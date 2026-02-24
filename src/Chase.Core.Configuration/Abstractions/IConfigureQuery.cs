namespace Chase.Core.Configuration.Abstractions;

/// <summary>只读查询接口</summary>
public interface IConfigureQuery
{
    /// <summary>按 Key 查询</summary>
    IConfigure? this[Guid key] { get; }

    /// <summary>按类型获取（支持索引）</summary>
    T? Get<T>(int index = 0) where T : class, IConfigure;

    /// <summary>获取指定类型的所有实例</summary>
    IReadOnlyList<T> GetAll<T>() where T : class, IConfigure;

    /// <summary>递归展平所有嵌套配置</summary>
    IReadOnlyList<IConfigure> Flatten();

    /// <summary>尝试获取</summary>
    bool TryGet<T>(out T? result, int index = 0) where T : class, IConfigure;

    /// <summary>是否包含指定 Key</summary>
    bool Contains(Guid key);
}
