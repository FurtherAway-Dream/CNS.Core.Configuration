using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Security;
using FluentAssertions;
using Xunit;

namespace Chase.Core.Configuration.Tests.Security;

/// <summary>
/// ConfigAccessControl 单元测试
/// </summary>
public sealed class ConfigAccessControlTests
{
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
