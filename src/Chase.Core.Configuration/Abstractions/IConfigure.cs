using Chase.Core.Abstractions;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>
/// 配置节接口 — 所有配置节的基础契约
/// </summary>
public interface IConfigure : INamed, IKeyed, IVersioned
{
    /// <summary>名称（可设置）</summary>
    new string Name { get; set; }

    /// <summary>恢复默认值</summary>
    void RestoreDefault(object? param = null);
}

/// <summary>Base 配置标记接口</summary>
public interface IBaseConfigure : IConfigure { }

/// <summary>Recipe 配置标记接口</summary>
public interface IRecipeConfigure : IConfigure { }

/// <summary>组合配置统一接口</summary>
public interface ICompositeConfigure : IConfigure
{
    /// <summary>子项类型</summary>
    Type ItemType { get; }

    /// <summary>获取所有子项</summary>
    IReadOnlyList<IConfigure> GetItems();

    /// <summary>添加子项</summary>
    void AddItem(IConfigure item);

    /// <summary>移除子项</summary>
    bool RemoveItem(IConfigure item);

    /// <summary>清除所有子项</summary>
    void ClearItems();
}

/// <summary>自验证接口</summary>
public interface ISelfValidatable
{
    /// <summary>执行验证</summary>
    IReadOnlyList<Models.ValidationResult> Validate();

    /// <summary>是否有效</summary>
    bool IsValid { get; }
}
