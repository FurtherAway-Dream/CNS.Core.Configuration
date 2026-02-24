using Chase.Core.Configuration.System;
using FluentAssertions;
using Xunit;

namespace Chase.Core.Configuration.Tests.System;

/// <summary>
/// JsonFileOperation 单元测试
/// </summary>
public sealed class JsonFileOperationTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _testFilePath;

    public JsonFileOperationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"JsonFileOperationTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _testFilePath = Path.Combine(_tempDir, "test.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void SetValue_GetValue_Should_Roundtrip()
    {
        // Arrange
        var sut = new JsonFileOperation(_testFilePath);

        // Act
        sut.SetValue("Database", "ConnectionString", "Server=localhost;Database=test");
        var result = sut.GetValue<string>("Database", "ConnectionString");

        // Assert
        result.Should().Be("Server=localhost;Database=test");
    }

    [Fact]
    public void GetValue_With_Default_When_Missing_Should_Return_Default()
    {
        // Arrange
        var sut = new JsonFileOperation(_testFilePath);

        // Act
        var result = sut.GetValue("NonExistent", "Key", "DefaultValue");

        // Assert
        result.Should().Be("DefaultValue");
    }

    [Fact]
    public void GetValue_Missing_Key_Should_Return_Default()
    {
        // Arrange
        var sut = new JsonFileOperation(_testFilePath);
        sut.SetValue("Section1", "Key1", "Value1");

        // Act
        var result = sut.GetValue("Section1", "MissingKey", "Default");

        // Assert
        result.Should().Be("Default");
    }

    [Fact]
    public void RemoveKey_Should_Remove_Key()
    {
        // Arrange
        var sut = new JsonFileOperation(_testFilePath);
        sut.SetValue("Section1", "Key1", "Value1");
        sut.SetValue("Section1", "Key2", "Value2");

        // Act
        var removed = sut.RemoveKey("Section1", "Key1");
        var value = sut.GetValue<string>("Section1", "Key1");

        // Assert
        removed.Should().BeTrue();
        value.Should().BeNull();
        sut.GetValue<string>("Section1", "Key2").Should().Be("Value2");
    }

    [Fact]
    public void RemoveKey_NonExistent_Should_Return_False()
    {
        // Arrange
        var sut = new JsonFileOperation(_testFilePath);

        // Act
        var removed = sut.RemoveKey("Section1", "NonExistent");

        // Assert
        removed.Should().BeFalse();
    }

    [Fact]
    public void GetKeys_Should_Return_All_Keys_In_Section()
    {
        // Arrange
        var sut = new JsonFileOperation(_testFilePath);
        sut.SetValue("Section1", "Key1", "Value1");
        sut.SetValue("Section1", "Key2", "Value2");
        sut.SetValue("Section1", "Key3", "Value3");

        // Act
        var keys = sut.GetKeys("Section1");

        // Assert
        keys.Should().HaveCount(3);
        keys.Should().Contain("Key1");
        keys.Should().Contain("Key2");
        keys.Should().Contain("Key3");
    }

    [Fact]
    public void GetKeys_NonExistent_Section_Should_Return_Empty()
    {
        // Arrange
        var sut = new JsonFileOperation(_testFilePath);

        // Act
        var keys = sut.GetKeys("NonExistent");

        // Assert
        keys.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveAsync_LoadAsync_Should_Persist_Data()
    {
        // Arrange
        var sut = new JsonFileOperation(_testFilePath);
        sut.SetValue("Database", "Host", "localhost");
        sut.SetValue("Database", "Port", 5432);
        sut.SetValue("Logging", "Level", "Debug");

        // Act
        var saveResult = await sut.SaveAsync();
        var sut2 = new JsonFileOperation(_testFilePath);
        var loadResult = await sut2.LoadAsync();

        // Assert
        saveResult.IsSuccess.Should().BeTrue();
        loadResult.IsSuccess.Should().BeTrue();

        sut2.GetValue<string>("Database", "Host").Should().Be("localhost");
        sut2.GetValue<int>("Database", "Port").Should().Be(5432);
        sut2.GetValue<string>("Logging", "Level").Should().Be("Debug");
    }

    [Fact]
    public async Task LoadAsync_NonExistent_File_Should_Succeed_With_Empty()
    {
        // Arrange
        var nonExistentPath = Path.Combine(_tempDir, "nonexistent.json");
        var sut = new JsonFileOperation(nonExistentPath);

        // Act
        var result = await sut.LoadAsync();

        // Assert
        result.IsSuccess.Should().BeTrue();
        sut.GetKeys("AnySection").Should().BeEmpty();
    }

    [Fact]
    public async Task SaveAsync_Should_Create_Directory_If_Not_Exists()
    {
        // Arrange
        var subDir = Path.Combine(_tempDir, "sub", "nested");
        var filePath = Path.Combine(subDir, "config.json");
        var sut = new JsonFileOperation(filePath);
        sut.SetValue("Test", "Key", "Value");

        // Act
        var result = await sut.SaveAsync();

        // Assert
        result.IsSuccess.Should().BeTrue();
        File.Exists(filePath).Should().BeTrue();
    }

    [Fact]
    public void SetValue_Multiple_Types_Should_Work()
    {
        // Arrange
        var sut = new JsonFileOperation(_testFilePath);

        // Act
        sut.SetValue("Types", "String", "text");
        sut.SetValue("Types", "Int", 42);
        sut.SetValue("Types", "Double", 3.14);
        sut.SetValue("Types", "Bool", true);

        // Assert
        sut.GetValue<string>("Types", "String").Should().Be("text");
        sut.GetValue<int>("Types", "Int").Should().Be(42);
        sut.GetValue<double>("Types", "Double").Should().BeApproximately(3.14, 0.001);
        sut.GetValue<bool>("Types", "Bool").Should().BeTrue();
    }

    [Fact]
    public void SetValue_Should_Overwrite_Existing()
    {
        // Arrange
        var sut = new JsonFileOperation(_testFilePath);
        sut.SetValue("Section", "Key", "OldValue");

        // Act
        sut.SetValue("Section", "Key", "NewValue");
        var result = sut.GetValue<string>("Section", "Key");

        // Assert
        result.Should().Be("NewValue");
    }

    [Fact]
    public void Multiple_Sections_Should_Be_Independent()
    {
        // Arrange
        var sut = new JsonFileOperation(_testFilePath);

        // Act
        sut.SetValue("Section1", "Key", "Value1");
        sut.SetValue("Section2", "Key", "Value2");
        sut.SetValue("Section3", "Key", "Value3");

        // Assert
        sut.GetValue<string>("Section1", "Key").Should().Be("Value1");
        sut.GetValue<string>("Section2", "Key").Should().Be("Value2");
        sut.GetValue<string>("Section3", "Key").Should().Be("Value3");
    }

    [Fact]
    public async Task SaveAsync_Should_Format_Json_Indented()
    {
        // Arrange
        var sut = new JsonFileOperation(_testFilePath);
        sut.SetValue("Test", "Key", "Value");

        // Act
        await sut.SaveAsync();
        var content = await File.ReadAllTextAsync(_testFilePath);

        // Assert
        content.Should().Contain("\n"); // 应该有换行符（格式化）
        content.Should().Contain("  "); // 应该有缩进
    }

    [Fact]
    public void Constructor_With_Null_Path_Should_Throw()
    {
        // Act
        var act = () => new JsonFileOperation(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }
}
