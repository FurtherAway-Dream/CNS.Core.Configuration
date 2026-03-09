using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Models.Exceptions;
using CNS.Core.Configuration.Security;
using FluentAssertions;
using Xunit;

namespace CNS.Core.Configuration.Tests.Security;

/// <summary>
/// ConfigLockService 单元测试
/// </summary>
public sealed class ConfigLockServiceTests
{
    /// <summary>
    /// 验证锁定操作应返回可释放的锁句柄
    /// </summary>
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

    /// <summary>
    /// 验证已锁定时 IsLocked 应返回 true
    /// </summary>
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

    /// <summary>
    /// 验证未锁定时 IsLocked 应返回 false
    /// </summary>
    [Fact]
    public void IsLocked_Should_Return_False_When_Not_Locked()
    {
        // Arrange
        var sut = new ConfigLockService();

        // Act & Assert
        sut.IsLocked(ConfigurationTier.Base).Should().BeFalse();
    }

    /// <summary>
    /// 验证释放锁句柄后应解除锁定
    /// </summary>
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

    /// <summary>
    /// 验证已锁定时 GetLockInfo 应返回锁定信息
    /// </summary>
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

    /// <summary>
    /// 验证未锁定时 GetLockInfo 应返回 null
    /// </summary>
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

    /// <summary>
    /// 验证对已锁定的层级再次锁定时应抛出异常
    /// </summary>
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

    /// <summary>
    /// 验证多个层级可以独立锁定互不影响
    /// </summary>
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

    /// <summary>
    /// 验证多次释放锁句柄应安全无异常
    /// </summary>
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

    /// <summary>
    /// 验证已锁定时调用 EnsureNotLocked 应抛出异常
    /// </summary>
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

    /// <summary>
    /// 验证未锁定时调用 EnsureNotLocked 不应抛出异常
    /// </summary>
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
