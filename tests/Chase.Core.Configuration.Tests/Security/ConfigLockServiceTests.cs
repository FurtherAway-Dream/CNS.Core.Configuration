using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Models.Exceptions;
using Chase.Core.Configuration.Security;
using FluentAssertions;
using Xunit;

namespace Chase.Core.Configuration.Tests.Security;

/// <summary>
/// ConfigLockService 单元测试
/// </summary>
public sealed class ConfigLockServiceTests
{
    [Fact]
    public void Lock_Should_Return_Disposable()
    {
        // Arrange
        var sut = new ConfigLockService();

        // Act
        var lockHandle = sut.Lock(ConfigurationTier.Base, "测试锁定");

        // Assert
        lockHandle.Should().NotBeNull();
        lockHandle.Should().BeAssignableTo<IDisposable>();
    }

    [Fact]
    public void IsLocked_Should_Return_True_When_Locked()
    {
        // Arrange
        var sut = new ConfigLockService();

        // Act
        using var lockHandle = sut.Lock(ConfigurationTier.Base, "测试锁定");

        // Assert
        sut.IsLocked(ConfigurationTier.Base).Should().BeTrue();
    }

    [Fact]
    public void IsLocked_Should_Return_False_When_Not_Locked()
    {
        // Arrange
        var sut = new ConfigLockService();

        // Act & Assert
        sut.IsLocked(ConfigurationTier.Base).Should().BeFalse();
    }

    [Fact]
    public void Dispose_Should_Unlock()
    {
        // Arrange
        var sut = new ConfigLockService();
        var lockHandle = sut.Lock(ConfigurationTier.Base, "测试锁定");

        // Act
        lockHandle.Dispose();

        // Assert
        sut.IsLocked(ConfigurationTier.Base).Should().BeFalse();
    }

    [Fact]
    public void GetLockInfo_Should_Return_Info_When_Locked()
    {
        // Arrange
        var sut = new ConfigLockService();
        var reason = "维护中";

        // Act
        using var lockHandle = sut.Lock(ConfigurationTier.Recipe, reason);
        var info = sut.GetLockInfo(ConfigurationTier.Recipe);

        // Assert
        info.Should().NotBeNull();
        info!.Tier.Should().Be(ConfigurationTier.Recipe);
        info.Reason.Should().Be(reason);
        info.LockedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void GetLockInfo_Should_Return_Null_When_Not_Locked()
    {
        // Arrange
        var sut = new ConfigLockService();

        // Act
        var info = sut.GetLockInfo(ConfigurationTier.Base);

        // Assert
        info.Should().BeNull();
    }

    [Fact]
    public void Lock_Already_Locked_Tier_Should_Throw()
    {
        // Arrange
        var sut = new ConfigLockService();
        using var firstLock = sut.Lock(ConfigurationTier.System, "第一次锁定");

        // Act
        var act = () => sut.Lock(ConfigurationTier.System, "第二次锁定");

        // Assert
        act.Should().Throw<ConfigLockedException>()
            .WithMessage("*System*已被锁定*");
    }

    [Fact]
    public void Multiple_Tiers_Can_Be_Locked_Independently()
    {
        // Arrange
        var sut = new ConfigLockService();

        // Act
        using var lock1 = sut.Lock(ConfigurationTier.System, "锁定系统");
        using var lock2 = sut.Lock(ConfigurationTier.Base, "锁定基础");

        // Assert
        sut.IsLocked(ConfigurationTier.System).Should().BeTrue();
        sut.IsLocked(ConfigurationTier.Base).Should().BeTrue();
        sut.IsLocked(ConfigurationTier.Recipe).Should().BeFalse();
    }

    [Fact]
    public void Dispose_Multiple_Times_Should_Be_Safe()
    {
        // Arrange
        var sut = new ConfigLockService();
        var lockHandle = sut.Lock(ConfigurationTier.Base, "测试");

        // Act
        lockHandle.Dispose();
        lockHandle.Dispose();
        lockHandle.Dispose();

        // Assert
        sut.IsLocked(ConfigurationTier.Base).Should().BeFalse();
    }

    [Fact]
    public void EnsureNotLocked_Should_Throw_When_Locked()
    {
        // Arrange
        var sut = new ConfigLockService();
        using var lockHandle = sut.Lock(ConfigurationTier.Recipe, "维护");

        // Act
        var act = () => sut.EnsureNotLocked(ConfigurationTier.Recipe);

        // Assert
        act.Should().Throw<ConfigLockedException>()
            .WithMessage("*Recipe*已锁定*维护*");
    }

    [Fact]
    public void EnsureNotLocked_Should_Not_Throw_When_Not_Locked()
    {
        // Arrange
        var sut = new ConfigLockService();

        // Act
        var act = () => sut.EnsureNotLocked(ConfigurationTier.Recipe);

        // Assert
        act.Should().NotThrow();
    }
}
