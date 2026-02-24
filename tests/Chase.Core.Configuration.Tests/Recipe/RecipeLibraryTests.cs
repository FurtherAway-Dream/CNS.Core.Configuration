using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Recipe;
using Chase.Core.Configuration.Tests.TestHelpers;
using FluentAssertions;
using Xunit;

namespace Chase.Core.Configuration.Tests.Recipe;

/// <summary>
/// RecipeLibrary 单元测试
/// </summary>
public sealed class RecipeLibraryTests : IDisposable
{
    private readonly string _tempDir;
    private readonly RecipeLibrary _sut;

    public RecipeLibraryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"RecipeLibraryTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _sut = new RecipeLibrary(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task CreateAsync_Should_Add_To_Index()
    {
        // Arrange
        var metadata = new RecipeMetadata
        {
            RecipeId = "Recipe001",
            DisplayName = "测试配方",
            Description = "用于单元测试",
            Category = "Test"
        };

        var sections = new List<IConfigure> { new TestConfigure() };

        // Act
        var result = await _sut.CreateAsync(metadata, sections);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Content.Should().Be("Recipe001");
        _sut.AllRecipes.Should().ContainSingle();
        _sut.AllRecipes[0].RecipeId.Should().Be("Recipe001");
    }

    [Fact]
    public void AllRecipes_Should_Return_All()
    {
        // Arrange
        var metadata1 = new RecipeMetadata { RecipeId = "R1", DisplayName = "Recipe 1" };
        var metadata2 = new RecipeMetadata { RecipeId = "R2", DisplayName = "Recipe 2" };
        var sections = new List<IConfigure> { new TestConfigure() };

        // Act
        _sut.CreateAsync(metadata1, sections).Wait();
        _sut.CreateAsync(metadata2, sections).Wait();

        // Assert
        _sut.AllRecipes.Should().HaveCount(2);
    }

    [Fact]
    public void Query_Should_Filter()
    {
        // Arrange
        var metadata1 = new RecipeMetadata { RecipeId = "R1", Category = "TypeA" };
        var metadata2 = new RecipeMetadata { RecipeId = "R2", Category = "TypeB" };
        var metadata3 = new RecipeMetadata { RecipeId = "R3", Category = "TypeA" };
        var sections = new List<IConfigure> { new TestConfigure() };

        _sut.CreateAsync(metadata1, sections).Wait();
        _sut.CreateAsync(metadata2, sections).Wait();
        _sut.CreateAsync(metadata3, sections).Wait();

        // Act
        var results = _sut.Query(m => m.Category == "TypeA");

        // Assert
        results.Should().HaveCount(2);
        results.Should().Contain(m => m.RecipeId == "R1");
        results.Should().Contain(m => m.RecipeId == "R3");
    }

    [Fact]
    public async Task DeleteAsync_Should_Soft_Delete()
    {
        // Arrange
        var metadata = new RecipeMetadata { RecipeId = "R1", DisplayName = "Test" };
        var sections = new List<IConfigure> { new TestConfigure() };
        await _sut.CreateAsync(metadata, sections);

        // Act
        var result = await _sut.DeleteAsync("R1");

        // Assert
        result.IsSuccess.Should().BeTrue();
        _sut.AllRecipes[0].IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_NonExistent_Should_Return_Failure()
    {
        // Act
        var result = await _sut.DeleteAsync("NonExistent");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("配方不存在");
    }

    [Fact]
    public async Task UpdateMetadataAsync_Should_Modify()
    {
        // Arrange
        var metadata = new RecipeMetadata { RecipeId = "R1", DisplayName = "Original" };
        var sections = new List<IConfigure> { new TestConfigure() };
        await _sut.CreateAsync(metadata, sections);

        // Act
        var result = await _sut.UpdateMetadataAsync("R1", m =>
        {
            m.DisplayName = "Updated";
            m.Description = "New Description";
        });

        // Assert
        result.IsSuccess.Should().BeTrue();
        _sut.AllRecipes[0].DisplayName.Should().Be("Updated");
        _sut.AllRecipes[0].Description.Should().Be("New Description");
    }

    [Fact]
    public async Task UpdateMetadataAsync_Should_Update_ModifiedAt()
    {
        // Arrange
        var metadata = new RecipeMetadata { RecipeId = "R1", DisplayName = "Test" };
        var sections = new List<IConfigure> { new TestConfigure() };
        await _sut.CreateAsync(metadata, sections);

        var originalModifiedAt = _sut.AllRecipes[0].ModifiedAt;
        await Task.Delay(10); // 确保时间差异

        // Act
        await _sut.UpdateMetadataAsync("R1", m => m.DisplayName = "Updated");

        // Assert
        _sut.AllRecipes[0].ModifiedAt.Should().BeAfter(originalModifiedAt);
    }

    [Fact]
    public async Task UpdateMetadataAsync_NonExistent_Should_Return_Failure()
    {
        // Act
        var result = await _sut.UpdateMetadataAsync("NonExistent", m => m.DisplayName = "Test");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("配方不存在");
    }

    [Fact]
    public async Task ImportAsync_Should_Copy_File()
    {
        // Arrange
        var sourceDir = Path.Combine(Path.GetTempPath(), $"ImportSource_{Guid.NewGuid():N}");
        Directory.CreateDirectory(sourceDir);
        var sourcePath = Path.Combine(sourceDir, "source.json");
        File.WriteAllText(sourcePath, "{\"test\":\"data\"}");

        try
        {
            // Act
            var result = await _sut.ImportAsync(sourcePath);

            // Assert
            result.IsSuccess.Should().BeTrue();
            File.Exists(Path.Combine(_tempDir, "source.json")).Should().BeTrue();
        }
        finally
        {
            if (Directory.Exists(sourceDir))
            {
                Directory.Delete(sourceDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task ImportAsync_NonExistent_File_Should_Return_Failure()
    {
        // Act
        var result = await _sut.ImportAsync("nonexistent.json");

        // Assert
        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task ExportAsync_Should_Copy_File()
    {
        // Arrange
        var recipeId = "R1";
        var sourcePath = Path.Combine(_tempDir, $"{recipeId}.json");
        File.WriteAllText(sourcePath, "{\"test\":\"data\"}");

        var targetPath = Path.Combine(_tempDir, "exported.json");

        // Act
        var result = await _sut.ExportAsync(recipeId, targetPath);

        // Assert
        result.IsSuccess.Should().BeTrue();
        File.Exists(targetPath).Should().BeTrue();
    }

    [Fact]
    public async Task ExportAsync_NonExistent_Recipe_Should_Return_Failure()
    {
        // Act
        var result = await _sut.ExportAsync("NonExistent", "target.json");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("配方文件不存在");
    }

    [Fact]
    public async Task GetHistoryAsync_Should_Return_Empty()
    {
        // Act
        var result = await _sut.GetHistoryAsync("R1");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Content.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateAsync_Should_Set_Timestamps()
    {
        // Arrange
        var metadata = new RecipeMetadata { RecipeId = "R1", DisplayName = "Test" };
        var sections = new List<IConfigure> { new TestConfigure() };

        // Act
        await _sut.CreateAsync(metadata, sections);

        // Assert
        _sut.AllRecipes[0].CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
        _sut.AllRecipes[0].ModifiedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void Constructor_Should_Create_Directory_If_Not_Exists()
    {
        // Arrange
        var newDir = Path.Combine(_tempDir, "newRecipeDir");

        // Act
        var library = new RecipeLibrary(newDir);

        // Assert
        Directory.Exists(newDir).Should().BeTrue();
    }

    [Fact]
    public async Task Index_Should_Persist_Across_Instances()
    {
        // Arrange
        var metadata = new RecipeMetadata { RecipeId = "R1", DisplayName = "Test" };
        var sections = new List<IConfigure> { new TestConfigure() };
        await _sut.CreateAsync(metadata, sections);

        // Act - 创建新实例
        var newLibrary = new RecipeLibrary(_tempDir);

        // Assert
        newLibrary.AllRecipes.Should().ContainSingle();
        newLibrary.AllRecipes[0].RecipeId.Should().Be("R1");
    }

    [Fact]
    public void Query_With_Complex_Predicate_Should_Work()
    {
        // Arrange
        var metadata1 = new RecipeMetadata
        {
            RecipeId = "R1",
            Category = "TypeA",
            Tags = new List<string> { "tag1", "tag2" }
        };
        var metadata2 = new RecipeMetadata
        {
            RecipeId = "R2",
            Category = "TypeB",
            Tags = new List<string> { "tag2", "tag3" }
        };
        var sections = new List<IConfigure> { new TestConfigure() };

        _sut.CreateAsync(metadata1, sections).Wait();
        _sut.CreateAsync(metadata2, sections).Wait();

        // Act
        var results = _sut.Query(m => m.Category == "TypeA" && m.Tags.Contains("tag1"));

        // Assert
        results.Should().ContainSingle();
        results[0].RecipeId.Should().Be("R1");
    }
}
