using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Serialization;
using CNS.Core.Configuration.Tests.TestHelpers;
using FluentAssertions;
using Xunit;

namespace CNS.Core.Configuration.Tests.Serialization;

/// <summary>ConfigureSerializer 单元测试</summary>
public sealed class ConfigureSerializerTests : IDisposable
{
    private readonly string _testDirectory;
    private readonly ConfigureSerializer _serializer;

    /// <summary>初始化测试环境，创建临时目录并注册测试类型</summary>
    public ConfigureSerializerTests()
    {
        _testDirectory = Path.Combine(Path.GetTempPath(), $"ConfigureSerializerTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testDirectory);
        _serializer = new ConfigureSerializer();
        _serializer.RegisterType(typeof(TestConfigure));
        _serializer.RegisterType(typeof(TestCompositeConfigure));
        _serializer.RegisterType(typeof(TestListConfigure));
        _serializer.RegisterType(typeof(TestNestedCompositeConfigure));
        _serializer.RegisterType(typeof(TestNestedListConfigure));
    }

    /// <summary>清理测试临时目录</summary>
    public void Dispose()
    {
        if (Directory.Exists(_testDirectory))
        {
            Directory.Delete(_testDirectory, true);
        }
    }

    /// <summary>验证 SerializeAllAsync 能正确写入 JSON 文件</summary>
    [Fact]
    public async Task SerializeAllAsync_ShouldWriteJsonFile()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "test.json");
        var sections = new List<IConfigure>
        {
            new TestConfigure { Speed = 100, Temperature = 25.0 }
        };

        // Act
        var result = await _serializer.SerializeAllAsync(filePath, sections);

        // Assert
        result.IsSuccess.Should().BeTrue();
        File.Exists(filePath).Should().BeTrue();
    }

    /// <summary>验证 SerializeAllAsync 在目录不存在时自动创建目录</summary>
    [Fact]
    public async Task SerializeAllAsync_ShouldCreateDirectory_WhenNotExists()
    {
        // Arrange
        var subDir = Path.Combine(_testDirectory, "subdir");
        var filePath = Path.Combine(subDir, "test.json");
        var sections = new List<IConfigure>
        {
            new TestConfigure { Speed = 100 }
        };

        // Act
        var result = await _serializer.SerializeAllAsync(filePath, sections);

        // Assert
        result.IsSuccess.Should().BeTrue();
        Directory.Exists(subDir).Should().BeTrue();
        File.Exists(filePath).Should().BeTrue();
    }

    /// <summary>验证 SerializeAllAsync 返回包含正确统计信息的序列化报告</summary>
    [Fact]
    public async Task SerializeAllAsync_ShouldReturnReport()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "test.json");
        var sections = new List<IConfigure>
        {
            new TestConfigure { Speed = 100 },
            new TestConfigure { Speed = 200 }
        };

        // Act
        var result = await _serializer.SerializeAllAsync(filePath, sections);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Content.Should().NotBeNull();
        result.Content!.Success.Should().BeTrue();
        result.Content.SectionCount.Should().Be(2);
        result.Content.FilePath.Should().Be(filePath);
        result.Content.FileSize.Should().BeGreaterThan(0);
    }

    /// <summary>验证 DeserializeAllAsync 能正确读取 JSON 文件并还原配置节</summary>
    [Fact]
    public async Task DeserializeAllAsync_ShouldReadJsonFile()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "test.json");
        var original = new TestConfigure { Speed = 300, Temperature = 50.0, Description = "Test" };
        await _serializer.SerializeAllAsync(filePath, new List<IConfigure> { original });

        // Act
        var result = await _serializer.DeserializeAllAsync(filePath);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Content.Should().NotBeNull();
        result.Content!.Sections.Should().HaveCount(1);
    }

    /// <summary>验证 DeserializeAllAsync 在文件不存在时返回失败结果</summary>
    [Fact]
    public async Task DeserializeAllAsync_ShouldReturnFailure_WhenFileNotExists()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "nonexistent.json");

        // Act
        var result = await _serializer.DeserializeAllAsync(filePath);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("文件不存在");
    }

    /// <summary>验证序列化后反序列化能完整保留数据（往返一致性）</summary>
    [Fact]
    public async Task Roundtrip_ShouldPreserveData()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "roundtrip.json");
        var original = new TestConfigure
        {
            Speed = 500,
            Temperature = 75.5,
            Description = "Roundtrip Test"
        };
        original.Version = "2.0";

        // Act - Serialize
        var serializeResult = await _serializer.SerializeAllAsync(filePath, new List<IConfigure> { original });

        // Act - Deserialize
        var deserializeResult = await _serializer.DeserializeAllAsync(filePath);

        // Assert
        serializeResult.IsSuccess.Should().BeTrue();
        deserializeResult.IsSuccess.Should().BeTrue();

        var deserialized = deserializeResult.Content!.Sections[0] as TestConfigure;
        deserialized.Should().NotBeNull();
        deserialized!.Speed.Should().Be(original.Speed);
        deserialized.Temperature.Should().Be(original.Temperature);
        deserialized.Description.Should().Be(original.Description);
        deserialized.Version.Should().Be(original.Version);
    }

    /// <summary>验证组合配置结构在序列化往返后保持完整</summary>
    [Fact]
    public async Task Roundtrip_ShouldPreserveCompositeStructure()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "composite.json");
        var composite = new TestNestedCompositeConfigure { GroupId = 42 };
        composite.Add(new TestConfigure { Speed = 100 });
        composite.Add(new TestConfigure { Speed = 200 });

        // Act - Serialize
        var serializeResult = await _serializer.SerializeAllAsync(filePath, new List<IConfigure> { composite });

        // Assert - Serialize
        serializeResult.IsSuccess.Should().BeTrue();
        File.Exists(filePath).Should().BeTrue();

        // Act - Deserialize
        var deserializeResult = await _serializer.DeserializeAllAsync(filePath);

        // Assert - Deserialize
        deserializeResult.IsSuccess.Should().BeTrue();
        deserializeResult.Content.Should().NotBeNull();
        deserializeResult.Content!.Sections.Should().HaveCount(1);

        var deserialized = deserializeResult.Content.Sections[0] as TestNestedCompositeConfigure;
        deserialized.Should().NotBeNull();
        deserialized!.GroupId.Should().Be(42);
        deserialized.Children.Should().HaveCount(2);
        deserialized.Children.Cast<TestConfigure>().Select(c => c.Speed)
            .Should().BeEquivalentTo(new[] { 100, 200 });
    }

    /// <summary>验证 SerializeOneAsync 能正确序列化单个配置节</summary>
    [Fact]
    public async Task SerializeOneAsync_ShouldSerializeSingleSection()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "single.json");
        var section = new TestConfigure { Speed = 123 };

        // Act
        var result = await _serializer.SerializeOneAsync(filePath, section);

        // Assert
        result.IsSuccess.Should().BeTrue();
        File.Exists(filePath).Should().BeTrue();
    }

    /// <summary>验证 DeserializeOneAsync 能正确反序列化单个配置节</summary>
    [Fact]
    public async Task DeserializeOneAsync_ShouldDeserializeSingleSection()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "single.json");
        var original = new TestConfigure { Speed = 456 };
        await _serializer.SerializeOneAsync(filePath, original);

        // Act
        var result = await _serializer.DeserializeOneAsync(filePath, typeof(TestConfigure));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Content.Should().NotBeNull();
        var deserialized = result.Content as TestConfigure;
        deserialized.Should().NotBeNull();
        deserialized!.Speed.Should().Be(456);
    }

    /// <summary>验证 DeserializeOneAsync 在类型不匹配时返回失败结果</summary>
    [Fact]
    public async Task DeserializeOneAsync_ShouldReturnFailure_WhenTypeNotFound()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "wrong_type.json");
        var original = new TestConfigure { Speed = 100 };
        await _serializer.SerializeOneAsync(filePath, original);

        // Act
        var result = await _serializer.DeserializeOneAsync(filePath, typeof(TestCompositeConfigure));

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("未找到类型");
    }

    /// <summary>验证 SerializeAllAsync 能正确处理包含多种类型的配置节列表</summary>
    [Fact]
    public async Task SerializeAllAsync_ShouldHandleMultipleSections()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "multiple.json");
        var sections = new List<IConfigure>
        {
            new TestConfigure { Speed = 100 },
            new TestCompositeConfigure { GroupId = 1 },
            new TestListConfigure()
        };

        // Act
        var result = await _serializer.SerializeAllAsync(filePath, sections);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Content!.SectionCount.Should().Be(3);
    }

    /// <summary>验证 DeserializeAllAsync 返回包含正确统计信息的反序列化报告</summary>
    [Fact]
    public async Task DeserializeAllAsync_ShouldReturnReport()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "report.json");
        var sections = new List<IConfigure>
        {
            new TestConfigure { Speed = 100 },
            new TestConfigure { Speed = 200 }
        };
        await _serializer.SerializeAllAsync(filePath, sections);

        // Act
        var result = await _serializer.DeserializeAllAsync(filePath);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Content.Should().NotBeNull();
        result.Content!.Success.Should().BeTrue();
        result.Content.Sections.Should().HaveCount(2);
        result.Content.Warnings.Should().BeEmpty();
        result.Content.Errors.Should().BeEmpty();
        result.Content.SkippedSections.Should().Be(0);
    }

    /// <summary>验证 RegisterType 注册类型后能正确反序列化对应配置</summary>
    [Fact]
    public async Task RegisterType_ShouldAllowDeserialization()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "registered.json");
        var original = new TestConfigure { Speed = 999 };
        await _serializer.SerializeAllAsync(filePath, new List<IConfigure> { original });

        // Act
        var result = await _serializer.DeserializeAllAsync(filePath);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Content!.Sections.Should().HaveCount(1);
    }

    /// <summary>验证 RegisterTypes 能批量注册多个类型并正确反序列化</summary>
    [Fact]
    public async Task RegisterTypes_ShouldAllowMultipleTypes()
    {
        // Arrange
        var newSerializer = new ConfigureSerializer();
        newSerializer.RegisterTypes(new[]
        {
            typeof(TestConfigure),
            typeof(TestCompositeConfigure)
        });

        var filePath = Path.Combine(_testDirectory, "multiple_types.json");
        var sections = new List<IConfigure>
        {
            new TestConfigure { Speed = 100 },
            new TestCompositeConfigure { GroupId = 1 }
        };

        // Act
        await newSerializer.SerializeAllAsync(filePath, sections);
        var result = await newSerializer.DeserializeAllAsync(filePath);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Content!.Sections.Should().HaveCount(2);
    }

    /// <summary>验证 SerializeAllAsync 能正确处理空配置节列表</summary>
    [Fact]
    public async Task SerializeAllAsync_ShouldHandleEmptyList()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "empty.json");
        var sections = new List<IConfigure>();

        // Act
        var result = await _serializer.SerializeAllAsync(filePath, sections);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Content!.SectionCount.Should().Be(0);
    }

    // ── C3：未知 $type 应记录 SkippedSections + Warning ─────────────────────────────

    /// <summary>C3: 文件中存在未知 $type 时，反序列化应跳过该节并记录警告（不静默消失）</summary>
    [Fact]
    public async Task DeserializeAllAsync_ShouldSkipUnknownType_WithWarning()
    {
        // Arrange — 手动构造包含未知 $type 的 JSON
        var filePath = Path.Combine(_testDirectory, "unknown_type.json");
        const string unknownTypeJson =
            """
            [
              {
                "$type": "CNS.Core.Configuration.Tests.TestHelpers.DoesNotExistConfigure, CNS.Core.Configuration.Tests"
              },
              {
                "$type": "CNS.Core.Configuration.Tests.TestHelpers.TestConfigure, CNS.Core.Configuration.Tests",
                "Speed": 42
              }
            ]
            """;
        await File.WriteAllTextAsync(filePath, unknownTypeJson);

        // Act
        var result = await _serializer.DeserializeAllAsync(filePath);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Content!.Sections.Should().HaveCount(1, "未知类型被跳过，仅保留已知类型");
        result.Content.SkippedSections.Should().Be(1);
        result.Content.Warnings.Should().HaveCount(1);
        result.Content.Warnings[0].Message.Should().NotBeNullOrEmpty();
    }

    // ── C1：属性类型不匹配时应记录 Warning（不静默丢失值）─────────────────────────

    /// <summary>C1: 属性值类型不匹配（如期望 int 收到 string）时，应记录警告而非静默保持默认值</summary>
    [Fact]
    public async Task DeserializeAllAsync_ShouldAddWarning_WhenPropertyTypeMismatch()
    {
        // Arrange — Speed 应为 int，故意写为字符串触发转换失败
        var filePath = Path.Combine(_testDirectory, "bad_property.json");
        const string badJson =
            """
            [
              {
                "$type": "CNS.Core.Configuration.Tests.TestHelpers.TestConfigure, CNS.Core.Configuration.Tests",
                "Speed": "not_a_number",
                "Temperature": 30.0
              }
            ]
            """;
        await File.WriteAllTextAsync(filePath, badJson);

        // Act
        var result = await _serializer.DeserializeAllAsync(filePath);

        // Assert — 节应成功加载（Speed 保持默认值），但要有 Warning
        result.IsSuccess.Should().BeTrue();
        result.Content!.Sections.Should().HaveCount(1, "节本身是可识别的，只是某个属性失败");
        result.Content.Warnings.Should().HaveCount(1, "Speed 属性反序列化失败应产生警告");
        result.Content.Warnings[0].PropertyName.Should().Be("Speed");
        var loaded = result.Content.Sections[0] as TestConfigure;
        loaded!.Speed.Should().Be(100, "失败属性保持默认值");
    }

    // ── C2：$items 子节点类型不匹配时应记录 Warning ─────────────────────────────

    /// <summary>C2: $items 中存在无法反序列化的子节点时，应跳过该子节点并记录警告</summary>
    [Fact]
    public async Task DeserializeAllAsync_ShouldAddWarning_WhenChildItemFails()
    {
        // Arrange — 手动构造包含无法反序列化子节点的 JSON
        var filePath = Path.Combine(_testDirectory, "bad_child.json");
        const string badChildJson =
            """
            [
              {
                "$type": "CNS.Core.Configuration.Tests.TestHelpers.TestNestedCompositeConfigure, CNS.Core.Configuration.Tests",
                "GroupId": 7,
                "$items": [
                  {
                    "$type": "CNS.Core.Configuration.Tests.TestHelpers.DoesNotExistConfigure, CNS.Core.Configuration.Tests"
                  },
                  {
                    "$type": "CNS.Core.Configuration.Tests.TestHelpers.TestConfigure, CNS.Core.Configuration.Tests",
                    "Speed": 77
                  }
                ]
              }
            ]
            """;
        await File.WriteAllTextAsync(filePath, badChildJson);

        // Act
        var result = await _serializer.DeserializeAllAsync(filePath);

        // Assert — 父节点成功，失败的子节点被跳过并有警告
        result.IsSuccess.Should().BeTrue();
        result.Content!.Sections.Should().HaveCount(1);
        var composite = result.Content.Sections[0] as TestNestedCompositeConfigure;
        composite!.Children.Should().HaveCount(1, "失败的子节点被跳过");
        result.Content.Warnings.Should().HaveCountGreaterThanOrEqualTo(1);
    }
}
