using CNS.Core.Abstractions;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Tests.TestHelpers;
using CNS.Core.Result;
using FluentAssertions;
using Moq;
using Xunit;

namespace CNS.Core.Configuration.Tests.Store;

/// <summary>
/// 验证 ConfigurationStoreBase.LoadAsync 对 IObjectMapper 的优先使用
/// </summary>
public class LoadAsyncMapperTests
{
    private readonly string _tempDir;

    public LoadAsyncMapperTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"cfg_mapper_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    /// <summary>
    /// 有 IObjectMapper 时，LoadAsync 对已注册节应调用 mapper.Map 而非 CopyProperties
    /// </summary>
    [Fact]
    public async Task LoadAsync_WithMapper_ShouldCallMapperMap()
    {
        // Arrange
        var mapperMock = new Mock<IObjectMapper>();
        var serialized = new TestConfigure { Speed = 200, Temperature = 50.0, Description = "from-file" };
        var existing = new TestConfigure { Speed = 100, Temperature = 25.0, Description = "original" };

        var serializerMock = CreateDeserializerMock(serialized);
        var filePath = Path.Combine(_tempDir, "base.json");
        File.WriteAllText(filePath, "{}"); // 文件存在即可

        // 使用 mapper 回调来模拟属性映射
        mapperMock.Setup(m => m.Map(It.IsAny<object>(), It.IsAny<object>()))
            .Callback<object, object>((src, dest) =>
            {
                if (src is TestConfigure s && dest is TestConfigure d)
                {
                    d.Speed = s.Speed;
                    d.Temperature = s.Temperature;
                    d.Description = s.Description;
                }
            });

        var store = new BaseConfiguration(filePath, serializerMock.Object, mapperMock.Object);
        store.Register(existing);

        // Act
        var result = await store.LoadAsync();

        // Assert
        result.IsSuccess.Should().BeTrue();
        mapperMock.Verify(m => m.Map(It.IsAny<object>(), It.IsAny<object>()), Times.Once);
        existing.Speed.Should().Be(200);
        existing.Temperature.Should().Be(50.0);
    }

    /// <summary>
    /// 无 IObjectMapper 时，LoadAsync 回退到 CopyProperties
    /// </summary>
    [Fact]
    public async Task LoadAsync_WithoutMapper_ShouldFallbackToCopyProperties()
    {
        // Arrange
        var serialized = new TestConfigure { Speed = 300, Temperature = 60.0, Description = "fallback" };
        var existing = new TestConfigure { Speed = 100, Temperature = 25.0, Description = "original" };

        var serializerMock = CreateDeserializerMock(serialized);
        var filePath = Path.Combine(_tempDir, "base_nomapper.json");
        File.WriteAllText(filePath, "{}");

        var store = new BaseConfiguration(filePath, serializerMock.Object); // 无 mapper
        store.Register(existing);

        // Act
        var result = await store.LoadAsync();

        // Assert
        result.IsSuccess.Should().BeTrue();
        existing.Speed.Should().Be(300);
        existing.Temperature.Should().Be(60.0);
        existing.Description.Should().Be("fallback");
    }

    /// <summary>
    /// ICompositeConfigure 类型应始终回退到 CopyProperties（即使有 mapper）
    /// </summary>
    [Fact]
    public async Task LoadAsync_WithComposite_ShouldAlwaysFallbackToCopyProperties()
    {
        // Arrange
        var mapperMock = new Mock<IObjectMapper>();
        var serialized = new TestCompositeConfigure { GroupId = 42 };
        var existing = new TestCompositeConfigure { GroupId = 0 };

        var serializerMock = CreateDeserializerMock(serialized);
        var filePath = Path.Combine(_tempDir, "composite.json");
        File.WriteAllText(filePath, "{}");

        var store = new BaseConfiguration(filePath, serializerMock.Object, mapperMock.Object);
        store.Register(existing);

        // Act
        var result = await store.LoadAsync();

        // Assert
        result.IsSuccess.Should().BeTrue();
        // mapper 不应被调用（因为 ICompositeConfigure 回退到 CopyProperties）
        mapperMock.Verify(m => m.Map(It.IsAny<object>(), It.IsAny<object>()), Times.Never);
        existing.GroupId.Should().Be(42);
    }

    /// <summary>
    /// 指针稳定性：LoadAsync 后对象引用不变
    /// </summary>
    [Fact]
    public async Task LoadAsync_ShouldPreserveObjectReference()
    {
        // Arrange
        var mapperMock = new Mock<IObjectMapper>();
        var serialized = new TestConfigure { Speed = 500 };
        var existing = new TestConfigure { Speed = 100 };
        var originalRef = existing;

        mapperMock.Setup(m => m.Map(It.IsAny<object>(), It.IsAny<object>()))
            .Callback<object, object>((src, dest) =>
            {
                if (src is TestConfigure s && dest is TestConfigure d) d.Speed = s.Speed;
            });

        var serializerMock = CreateDeserializerMock(serialized);
        var filePath = Path.Combine(_tempDir, "ref.json");
        File.WriteAllText(filePath, "{}");

        var store = new BaseConfiguration(filePath, serializerMock.Object, mapperMock.Object);
        store.Register(existing);

        // Act
        await store.LoadAsync();

        // Assert — 同一引用
        store.Get<TestConfigure>().Should().BeSameAs(originalRef);
    }

    /// <summary>
    /// 非 ConfigureBase 类型即使注入 mapper 也应回退到 CopyProperties，避免未注册映射异常
    /// </summary>
    [Fact]
    public async Task LoadAsync_WithNonConfigureBase_ShouldFallbackWithoutMapperCall()
    {
        // Arrange
        var mapperMock = new Mock<IObjectMapper>(MockBehavior.Strict);
        var key = Guid.NewGuid();
        var serialized = new LegacyConfigure { Key = key, Name = "new-name", Version = "2.0" };
        var existing = new LegacyConfigure { Key = key, Name = "old-name", Version = "1.0" };

        var serializerMock = CreateDeserializerMock(serialized);
        var filePath = Path.Combine(_tempDir, "legacy.json");
        File.WriteAllText(filePath, "{}");

        var store = new BaseConfiguration(filePath, serializerMock.Object, mapperMock.Object);
        store.Register(existing);

        // Act
        var result = await store.LoadAsync();

        // Assert
        result.IsSuccess.Should().BeTrue();
        existing.Name.Should().Be("new-name");
        existing.Version.Should().Be("2.0");
        mapperMock.Verify(m => m.Map(It.IsAny<object>(), It.IsAny<object>()), Times.Never);
    }

    private static Mock<IConfigureSerializer> CreateDeserializerMock(IConfigure section)
    {
        var mock = new Mock<IConfigureSerializer>();
        var report = new DeserializationReport
        {
            Success = true,
            Sections = new[] { section },
        };
        mock.Setup(s => s.DeserializeAllAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RecordResult<DeserializationReport>.CreateSuccess(report));
        return mock;
    }

    private sealed class LegacyConfigure : IConfigure
    {
        public string Name { get; set; } = string.Empty;
        public Guid Key { get; set; }
        public string Version { get; set; } = "1.0";
        public void RestoreDefault(object? param = null) { }
    }
}
