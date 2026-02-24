using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Models.Exceptions;

namespace Chase.Core.Configuration.Security;

/// <summary>
/// 配置访问控制实现
/// <para>三级权限：Operator（只读）、Engineer（Base+Recipe）、Admin（全部）</para>
/// </summary>
public sealed class ConfigAccessControl : IAccessControl
{
    /// <summary>操作员角色</summary>
    public const string RoleOperator = "Operator";
    /// <summary>工程师角色</summary>
    public const string RoleEngineer = "Engineer";
    /// <summary>管理员角色</summary>
    public const string RoleAdmin = "Admin";

    private readonly Dictionary<string, string> _userRoles = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>设置用户角色</summary>
    public void SetUserRole(string operatorId, string role)
    {
        _userRoles[operatorId] = role;
    }

    /// <inheritdoc />
    public bool CanModify(string operatorId, ConfigurationTier tier)
    {
        var role = GetRole(operatorId);
        return tier switch
        {
            ConfigurationTier.System => role == RoleAdmin,
            ConfigurationTier.Base => role is RoleEngineer or RoleAdmin,
            ConfigurationTier.Recipe => role is RoleEngineer or RoleAdmin,
            _ => false,
        };
    }

    /// <inheritdoc />
    public bool CanRead(string operatorId, ConfigurationTier tier)
    {
        // 所有角色都可以读取
        return _userRoles.ContainsKey(operatorId);
    }

    /// <inheritdoc />
    public void EnsureCanModify(string operatorId, ConfigurationTier tier)
    {
        if (!CanModify(operatorId, tier))
        {
            throw new UnauthorizedAccessException(
                $"用户 '{operatorId}' 无权修改 {tier} 级配置");
        }
    }

    private string GetRole(string operatorId)
    {
        return _userRoles.TryGetValue(operatorId, out var role) ? role : RoleOperator;
    }
}
