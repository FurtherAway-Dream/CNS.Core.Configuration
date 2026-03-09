using CNS.Core.Configuration.Store;
using CNS.Core.Configuration.Tests.TestHelpers;
using FluentAssertions;
using Xunit;

namespace CNS.Core.Configuration.Tests.Store;

/// <summary>
/// InMemoryConfigureContainer 单元测试
/// </summary>
public sealed class InMemoryConfigureContainerTests
{
    private readonly InMemoryConfigureContainer _sut = new();

    /// <summary>新容器应为空</summary>
    [Fact]
    public void NewContainer_ShouldBeEmpty()
    {
        _sut.Sections.Should().BeEmpty();
        _sut.Flatten().Should().BeEmpty();
    }

    /// <summary>注册后应可查询</summary>
    [Fact]
    public void Register_ShouldAddSection()
    {
        var config = new TestConfigure { Name = "Test1" };
        _sut.Register(config);

        _sut.Sections.Should().HaveCount(1);
        _sut.Contains(config.Key).Should().BeTrue();
        _sut[config.Key].Should().BeSameAs(config);
    }

    /// <summary>同 Key 注册应覆盖</summary>
    [Fact]
    public void Register_SameKey_ShouldOverwrite()
    {
        var config1 = new TestConfigure { Name = "V1", Speed = 100 };
        _sut.Register(config1);

        var config2 = new TestConfigure { Name = "V2", Speed = 200 };
        _sut.Register(config2);

        _sut.Sections.Should().HaveCount(1);
        _sut.Get<TestConfigure>()!.Speed.Should().Be(200);
    }

    /// <summary>Remove 应移除并返回 true</summary>
    [Fact]
    public void Remove_ExistingKey_ShouldReturnTrue()
    {
        var config = new TestConfigure();
        _sut.Register(config);

        _sut.Remove(config.Key).Should().BeTrue();
        _sut.Sections.Should().BeEmpty();
        _sut.Contains(config.Key).Should().BeFalse();
    }

    /// <summary>Remove 不存在的 Key 应返回 false</summary>
    [Fact]
    public void Remove_NonExistingKey_ShouldReturnFalse()
    {
        _sut.Remove(Guid.NewGuid()).Should().BeFalse();
    }

    /// <summary>Get 按类型查询</summary>
    [Fact]
    public void Get_ShouldReturnByType()
    {
        var config = new TestConfigure { Speed = 42 };
        _sut.Register(config);

        _sut.Get<TestConfigure>()!.Speed.Should().Be(42);
    }

    /// <summary>Get 不存在的类型应返回 null</summary>
    [Fact]
    public void Get_NonExistingType_ShouldReturnNull()
    {
        _sut.Get<TestConfigure>().Should().BeNull();
    }

    /// <summary>GetAll 应返回所有匹配类型</summary>
    [Fact]
    public void GetAll_ShouldReturnAllOfType()
    {
        var config = new TestConfigure();
        _sut.Register(config);

        _sut.GetAll<TestConfigure>().Should().HaveCount(1);
    }

    /// <summary>TryGet 存在时应返回 true</summary>
    [Fact]
    public void TryGet_Existing_ShouldReturnTrue()
    {
        _sut.Register(new TestConfigure());

        _sut.TryGet<TestConfigure>(out var result).Should().BeTrue();
        result.Should().NotBeNull();
    }

    /// <summary>TryGet 不存在时应返回 false</summary>
    [Fact]
    public void TryGet_NonExisting_ShouldReturnFalse()
    {
        _sut.TryGet<TestConfigure>(out var result).Should().BeFalse();
        result.Should().BeNull();
    }

    /// <summary>Flatten 应递归展开组合配置</summary>
    [Fact]
    public void Flatten_ShouldIncludeCompositeChildren()
    {
        var composite = new TestCompositeConfigure { Name = "Group" };
        composite.AddItem(new TestConfigure { Name = "Child1" });
        composite.AddItem(new TestConfigure { Name = "Child2" });
        _sut.Register(composite);

        var flat = _sut.Flatten();
        // 1 composite + 2 children
        flat.Should().HaveCount(3);
    }

    /// <summary>注册 null 应抛异常</summary>
    [Fact]
    public void Register_Null_ShouldThrow()
    {
        var act = () => _sut.Register(null!);
        act.Should().Throw<ArgumentNullException>();
    }

    /// <summary>并发注册应线程安全</summary>
    [Fact]
    public async Task ConcurrentRegister_ShouldBeThreadSafe()
    {
        var tasks = Enumerable.Range(0, 100).Select(_ => Task.Run(() =>
        {
            _sut.Register(new TestConfigure());
        }));

        await Task.WhenAll(tasks);

        // TestConfigure 的 Key 是确定性的，所以最终只有 1 个
        _sut.Sections.Should().HaveCount(1);
    }

    /// <summary>按 Key 索引不存在时应返回 null</summary>
    [Fact]
    public void Indexer_NonExistingKey_ShouldReturnNull()
    {
        _sut[Guid.NewGuid()].Should().BeNull();
    }
}