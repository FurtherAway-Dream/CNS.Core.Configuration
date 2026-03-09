using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Security;
using FluentAssertions;
using Xunit;

namespace CNS.Core.Configuration.Tests.Security;

/// <summary>
/// ConfigAccessControl 单元测试
/// </summary>
public sealed class ConfigAccessControlTests
{
    /// <summary>
    /// 验证管理员角色可以修改所有配置层级
    /// </summary>
    [Fact]
    public void Admin_Can_Modify_All_Tiers()
    {
        // Arrange
        var sut = new ConfigAccessControl();
        sut.SetUserRole("admin1", ConfigAccessControl.RoleAdmin);

        // Act & Assert
        sut.CanModify("admin1", ConfigurationTier.System).Should().BeTrue();
        sut.CanModify("admin1", ConfigurationTier.Base).Should().BeTrue();
        sut.CanModify("admin1", ConfigurationTier.Recipe).Should().BeTrue();
    }

    /// <summary>
    /// 验证工程师角色可以修改基础层和配方层，但不能修改系统层
    /// </summary>
    [Fact]
    public void Engineer_Can_Modify_Base_And_Recipe()
    {
        // Arrange
        var sut = new ConfigAccessControl();
        sut.SetUserRole("engineer1", ConfigAccessControl.RoleEngineer);

        // Act & Assert
        sut.CanModify("engineer1", ConfigurationTier.System).Should().BeFalse();
        sut.CanModify("engineer1", ConfigurationTier.Base).Should().BeTrue();
        sut.CanModify("engineer1", ConfigurationTier.Recipe).Should().BeTrue();
    }

    /// <summary>
    /// 验证操作员角色不能修改任何配置层级
    /// </summary>
    [Fact]
    public void Operator_Cannot_Modify_Any_Tier()
    {
        // Arrange
        var sut = new ConfigAccessControl();
        sut.SetUserRole("operator1", ConfigAccessControl.RoleOperator);

        // Act & Assert
        sut.CanModify("operator1", ConfigurationTier.System).Should().BeFalse();
        sut.CanModify("operator1", ConfigurationTier.Base).Should().BeFalse();
        sut.CanModify("operator1", ConfigurationTier.Recipe).Should().BeFalse();
    }

    /// <summary>
    /// 验证未知用户默认使用操作员角色权限
    /// </summary>
    [Fact]
    public void Unknown_User_Defaults_To_Operator_Role()
    {
        // Arrange
        var sut = new ConfigAccessControl();

        // Act & Assert
        sut.CanModify("unknownUser", ConfigurationTier.System).Should().BeFalse();
        sut.CanModify("unknownUser", ConfigurationTier.Base).Should().BeFalse();
        sut.CanModify("unknownUser", ConfigurationTier.Recipe).Should().BeFalse();
    }

    /// <summary>
    /// 验证所有角色均具有读取权限
    /// </summary>
    [Fact]
    public void All_Roles_Can_Read()
    {
        // Arrange
        var sut = new ConfigAccessControl();
        sut.SetUserRole("admin1", ConfigAccessControl.RoleAdmin);
        sut.SetUserRole("engineer1", ConfigAccessControl.RoleEngineer);
        sut.SetUserRole("operator1", ConfigAccessControl.RoleOperator);

        // Act & Assert
        sut.CanRead("admin1", ConfigurationTier.System).Should().BeTrue();
        sut.CanRead("engineer1", ConfigurationTier.Base).Should().BeTrue();
        sut.CanRead("operator1", ConfigurationTier.Recipe).Should().BeTrue();
    }

    /// <summary>
    /// 验证无权限用户调用 EnsureCanModify 时应抛出异常
    /// </summary>
    [Fact]
    public void EnsureCanModify_Should_Throw_For_Unauthorized()
    {
        // Arrange
        var sut = new ConfigAccessControl();
        sut.SetUserRole("operator1", ConfigAccessControl.RoleOperator);

        // Act
        var act = () => sut.EnsureCanModify("operator1", ConfigurationTier.System);

        // Assert
        act.Should().Throw<UnauthorizedAccessException>()
            .WithMessage("*operator1*无权修改*System*");
    }

    /// <summary>
    /// 验证有权限用户调用 EnsureCanModify 时不应抛出异常
    /// </summary>
    [Fact]
    public void EnsureCanModify_Should_Not_Throw_For_Authorized()
    {
        // Arrange
        var sut = new ConfigAccessControl();
        sut.SetUserRole("admin1", ConfigAccessControl.RoleAdmin);

        // Act
        var act = () => sut.EnsureCanModify("admin1", ConfigurationTier.System);

        // Assert
        act.Should().NotThrow();
    }

    /// <summary>
    /// 验证设置用户角色时不区分大小写
    /// </summary>
    [Fact]
    public void SetUserRole_Should_Be_Case_Insensitive()
    {
        // Arrange
        var sut = new ConfigAccessControl();
        sut.SetUserRole("User1", ConfigAccessControl.RoleAdmin);

        // Act & Assert
        sut.CanModify("user1", ConfigurationTier.System).Should().BeTrue();
        sut.CanModify("USER1", ConfigurationTier.System).Should().BeTrue();
    }

    /// <summary>
    /// 验证重复设置用户角色时应更新为最新角色
    /// </summary>
    [Fact]
    public void SetUserRole_Should_Update_Existing_User()
    {
        // Arrange
        var sut = new ConfigAccessControl();
        sut.SetUserRole("user1", ConfigAccessControl.RoleOperator);

        // Act
        sut.SetUserRole("user1", ConfigAccessControl.RoleAdmin);

        // Assert
        sut.CanModify("user1", ConfigurationTier.System).Should().BeTrue();
    }
}
