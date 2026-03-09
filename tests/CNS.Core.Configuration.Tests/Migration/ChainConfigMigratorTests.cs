using System.Text.Json.Nodes;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Migration;
using FluentAssertions;
using Xunit;

namespace CNS.Core.Configuration.Tests.Migration;

/// <summary>
/// ChainConfigMigrator 单元测试
/// </summary>
public sealed class ChainConfigMigratorTests : IDisposable
{
    private readonly string _tempDir;

    /// <summary>初始化测试环境</summary>
    public ChainConfigMigratorTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"ConfigMigratorTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    /// <summary>清理测试环境</summary>
    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    /// <summary>当版本匹配迁移步骤时 NeedsMigration 应返回 true</summary>
    [Fact]
    public void NeedsMigration_Should_Return_True_When_Version_Matches_Step()
    {
        // Arrange
        var sut = new ChainConfigMigrator();
        var step = new TestMigrationStep("1.0", "2.0");
        sut.RegisterStep(step);

        var filePath = Path.Combine(_tempDir, "config.json");
        File.WriteAllText(filePath, "{\"Version\":\"1.0\",\"Data\":\"test\"}");

        // Act
        var result = sut.NeedsMigration(filePath);

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>未知版本时 NeedsMigration 应返回 false</summary>
    [Fact]
    public void NeedsMigration_Should_Return_False_For_Unknown_Version()
    {
        // Arrange
        var sut = new ChainConfigMigrator();
        var step = new TestMigrationStep("1.0", "2.0");
        sut.RegisterStep(step);

        var filePath = Path.Combine(_tempDir, "config.json");
        File.WriteAllText(filePath, "{\"Version\":\"3.0\",\"Data\":\"test\"}");

        // Act
        var result = sut.NeedsMigration(filePath);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>文件不存在时 NeedsMigration 应返回 false</summary>
    [Fact]
    public void NeedsMigration_Should_Return_False_For_NonExistent_File()
    {
        // Arrange
        var sut = new ChainConfigMigrator();
        var filePath = Path.Combine(_tempDir, "nonexistent.json");

        // Act
        var result = sut.NeedsMigration(filePath);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>MigrateAsync 应按链式顺序应用迁移步骤</summary>
    [Fact]
    public async Task MigrateAsync_Should_Apply_Chain_Of_Steps()
    {
        // Arrange
        var sut = new ChainConfigMigrator();
        sut.RegisterStep(new TestMigrationStep("1.0", "2.0"));
        sut.RegisterStep(new TestMigrationStep("2.0", "3.0"));

        var filePath = Path.Combine(_tempDir, "config.json");
        File.WriteAllText(filePath, "{\"Version\":\"1.0\",\"OldField\":\"value\"}");

        // Act
        var result = await sut.MigrateAsync(filePath);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var content = await File.ReadAllTextAsync(filePath);
        var json = JsonNode.Parse(content) as JsonObject;
        json.Should().NotBeNull();
        json!["Version"]?.GetValue<string>().Should().Be("3.0");
        json["Migrated"]?.GetValue<bool>().Should().BeTrue();
    }

    /// <summary>文件不存在时 MigrateAsync 应返回失败结果</summary>
    [Fact]
    public async Task MigrateAsync_With_NonExistent_File_Should_Return_Failure()
    {
        // Arrange
        var sut = new ChainConfigMigrator();
        var filePath = Path.Combine(_tempDir, "nonexistent.json");

        // Act
        var result = await sut.MigrateAsync(filePath);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("文件不存在");
    }

    /// <summary>无版本号时 MigrateAsync 应跳过迁移</summary>
    [Fact]
    public async Task MigrateAsync_With_No_Version_Should_Skip()
    {
        // Arrange
        var sut = new ChainConfigMigrator();
        sut.RegisterStep(new TestMigrationStep("1.0", "2.0"));

        var filePath = Path.Combine(_tempDir, "config.json");
        var originalContent = "{\"Data\":\"test\"}";
        File.WriteAllText(filePath, originalContent);

        // Act
        var result = await sut.MigrateAsync(filePath);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var content = await File.ReadAllTextAsync(filePath);
        // 内容应该保持不变（可能格式化）
        content.Should().Contain("\"Data\"");
    }

    /// <summary>MigrateAsync 应能处理 JSON 数组格式</summary>
    [Fact]
    public async Task MigrateAsync_Should_Handle_JsonArray()
    {
        // Arrange
        var sut = new ChainConfigMigrator();
        sut.RegisterStep(new TestMigrationStep("1.0", "2.0"));

        var filePath = Path.Combine(_tempDir, "config.json");
        File.WriteAllText(filePath, "[{\"Version\":\"1.0\",\"Item\":1},{\"Version\":\"1.0\",\"Item\":2}]");

        // Act
        var result = await sut.MigrateAsync(filePath);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var content = await File.ReadAllTextAsync(filePath);
        var json = JsonNode.Parse(content) as JsonArray;
        json.Should().NotBeNull();
        json!.Count.Should().Be(2);
    }

    /// <summary>注册步骤应按 FromVersion 排序</summary>
    [Fact]
    public async Task RegisterStep_Should_Sort_By_FromVersion()
    {
        // Arrange
        var sut = new ChainConfigMigrator();

        // Act - 乱序注册
        sut.RegisterStep(new TestMigrationStep("3.0", "4.0"));
        sut.RegisterStep(new TestMigrationStep("1.0", "2.0"));
        sut.RegisterStep(new TestMigrationStep("2.0", "3.0"));

        // Assert - 通过迁移链验证排序
        var filePath = Path.Combine(_tempDir, "config.json");
        File.WriteAllText(filePath, "{\"Version\":\"1.0\"}");

        var result = await sut.MigrateAsync(filePath);
        result.IsSuccess.Should().BeTrue();

        var content = File.ReadAllText(filePath);
        var json = JsonNode.Parse(content) as JsonObject;
        json!["Version"]?.GetValue<string>().Should().Be("4.0");
    }

    /// <summary>MigrateAsync 应在无更多步骤时停止迁移</summary>
    [Fact]
    public async Task MigrateAsync_Should_Stop_When_No_More_Steps()
    {
        // Arrange
        var sut = new ChainConfigMigrator();
        sut.RegisterStep(new TestMigrationStep("1.0", "2.0"));
        // 没有 2.0 -> 3.0 的步骤

        var filePath = Path.Combine(_tempDir, "config.json");
        File.WriteAllText(filePath, "{\"Version\":\"1.0\"}");

        // Act
        var result = await sut.MigrateAsync(filePath);

        // Assert
        result.IsSuccess.Should().BeTrue();

        var content = await File.ReadAllTextAsync(filePath);
        var json = JsonNode.Parse(content) as JsonObject;
        json!["Version"]?.GetValue<string>().Should().Be("2.0");
    }

    /// <summary>测试用迁移步骤</summary>
    private sealed class TestMigrationStep : IConfigMigrationStep
    {
        public string FromVersion { get; }
        public string ToVersion { get; }

        public TestMigrationStep(string fromVersion, string toVersion)
        {
            FromVersion = fromVersion;
            ToVersion = toVersion;
        }

        public void Migrate(JsonObject node)
        {
            node["Version"] = ToVersion;
            node["Migrated"] = true;
        }
    }
}
