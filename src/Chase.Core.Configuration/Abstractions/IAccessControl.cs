using Chase.Core.Configuration.Models;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>访问控制</summary>
public interface IAccessControl
{
    /// <summary>是否可修改</summary>
    bool CanModify(string operatorId, ConfigurationTier tier);

    /// <summary>是否可读</summary>
    bool CanRead(string operatorId, ConfigurationTier tier);

    /// <summary>确保可修改（否则抛异常）</summary>
    void EnsureCanModify(string operatorId, ConfigurationTier tier);
}
