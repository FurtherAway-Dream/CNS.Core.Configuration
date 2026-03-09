using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Recipe;
using CNS.Core.Configuration.Tests.TestHelpers;
using CNS.Core.Result;
using FluentAssertions;
using Xunit;

namespace CNS.Core.Configuration.Tests.Recipe;

/// <summary>
/// RecipeLibrary 单元测试
/// </summary>
public sealed class RecipeLibraryTests : IDisposable
{
    private readonly string _tempDir;
    private readonly RecipeLibrary _sut;

    /// <summary>初始化测试环境</summary>
    public RecipeLibraryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"RecipeLibraryTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _sut = new RecipeLibrary(_tempDir);
    }

    /// <summary>清理测试环境</summary>
    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    /// <summary>CreateAsync 应将配方添加到索引</summary>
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

    /// <summary>AllRecipes 应返回所有配方</summary>
    [Fact]
    public async Task AllRecipes_Should_Return_All()
    {
        // Arrange
        var metadata1 = new RecipeMetadata { RecipeId = "R1", DisplayName = "Recipe 1" };
        var metadata2 = new RecipeMetadata { RecipeId = "R2", DisplayName = "Recipe 2" };
        var sections = new List<IConfigure> { new TestConfigure() };

        // Act
        await _sut.CreateAsync(metadata1, sections);
        await _sut.CreateAsync(metadata2, sections);

        // Assert
        _sut.AllRecipes.Should().HaveCount(2);
    }

    /// <summary>Query 应按条件过滤配方</summary>
    [Fact]
    public async Task Query_Should_Filter()
    {
        // Arrange
        var metadata1 = new RecipeMetadata { RecipeId = "R1", Category = "TypeA" };
        var metadata2 = new RecipeMetadata { RecipeId = "R2", Category = "TypeB" };
        var metadata3 = new RecipeMetadata { RecipeId = "R3", Category = "TypeA" };
        var sections = new List<IConfigure> { new TestConfigure() };

        await _sut.CreateAsync(metadata1, sections);
        await _sut.CreateAsync(metadata2, sections);
        await _sut.CreateAsync(metadata3, sections);

        // Act
        var results = _sut.Query(m => m.Category == "TypeA");

        // Assert
        results.Should().HaveCount(2);
        results.Should().Contain(m => m.RecipeId == "R1");
        results.Should().Contain(m => m.RecipeId == "R3");
    }

    /// <summary>DeleteAsync 应执行软删除</summary>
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

    /// <summary>删除不存在的配方应返回失败结果</summary>
    [Fact]
    public async Task DeleteAsync_NonExistent_Should_Return_Failure()
    {
        // Act
        var result = await _sut.DeleteAsync("NonExistent");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("配方不存在");
    }

    /// <summary>UpdateMetadataAsync 应修改配方元数据</summary>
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

    /// <summary>UpdateMetadataAsync 应更新 ModifiedAt 时间戳</summary>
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

    /// <summary>更新不存在的配方元数据应返回失败结果</summary>
    [Fact]
    public async Task UpdateMetadataAsync_NonExistent_Should_Return_Failure()
    {
        // Act
        var result = await _sut.UpdateMetadataAsync("NonExistent", m => m.DisplayName = "Test");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("配方不存在");
    }

    /// <summary>ImportAsync 应复制文件到配方库</summary>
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

    /// <summary>导入不存在的文件应返回失败结果</summary>
    [Fact]
    public async Task ImportAsync_NonExistent_File_Should_Return_Failure()
    {
        // Act
        var result = await _sut.ImportAsync("nonexistent.json");

        // Assert
        result.IsSuccess.Should().BeFalse();
    }

    /// <summary>ExportAsync 应复制文件到目标路径</summary>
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

    /// <summary>导出不存在的配方应返回失败结果</summary>
    [Fact]
    public async Task ExportAsync_NonExistent_Recipe_Should_Return_Failure()
    {
        // Act
        var result = await _sut.ExportAsync("NonExistent", "target.json");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("配方文件不存在");
    }

    /// <summary>GetHistoryAsync 应返回空历史记录</summary>
    [Fact]
    public async Task GetHistoryAsync_Should_Return_Empty()
    {
        // Act
        var result = await _sut.GetHistoryAsync("R1");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Content.Should().BeEmpty();
    }

    /// <summary>CreateAsync 应设置时间戳</summary>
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

    /// <summary>构造函数应在目录不存在时自动创建</summary>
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

    /// <summary>索引应在不同实例间持久化</summary>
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

    /// <summary>使用序列化器时 CreateAsync 应将数据文件写入分类子目录，文件名为 DisplayName</summary>
    [Fact]
    public async Task CreateAsync_WithSerializer_Should_WriteDataFile_In_CategoryFolder()
    {
        // Arrange
        var lib = new RecipeLibrary(_tempDir, new StubConfigureSerializer());
        var metadata = new RecipeMetadata
        {
            RecipeId = "cat001",
            DisplayName = "Test",
            Category = "AOI"
        };

        // Act
        var result = await lib.CreateAsync(metadata, new List<IConfigure> { new TestConfigure() });

        // Assert
        result.IsSuccess.Should().BeTrue();
        var expectedPath = Path.Combine(_tempDir, "AOI", "Test.json");  // DisplayName 作为文件名
        File.Exists(expectedPath).Should().BeTrue();
    }

    /// <summary>CreateAsync 应在元数据中设置基于 DisplayName 的 RelativePath</summary>
    [Fact]
    public async Task CreateAsync_Should_SetRelativePath_In_Metadata()
    {
        // Arrange
        var lib = new RecipeLibrary(_tempDir, new StubConfigureSerializer());
        var metadata = new RecipeMetadata { RecipeId = "rp001", DisplayName = "MyRecipe", Category = "AVI" };

        // Act
        await lib.CreateAsync(metadata, new List<IConfigure> { new TestConfigure() });

        // Assert
        lib.AllRecipes[0].RelativePath.Should().Be(Path.Combine("AVI", "MyRecipe.json"));
    }

    /// <summary>GetFullPath 应返回基于 DisplayName 的分类目录路径</summary>
    [Fact]
    public async Task GetFullPath_Should_Return_CategoryBasedPath()
    {
        // Arrange
        var lib = new RecipeLibrary(_tempDir, new StubConfigureSerializer());
        var metadata = new RecipeMetadata { RecipeId = "fp001", DisplayName = "FpRecipe", Category = "General" };
        await lib.CreateAsync(metadata, new List<IConfigure> { new TestConfigure() });

        // Act
        var fullPath = lib.GetFullPath("fp001");

        // Assert
        fullPath.Should().Be(Path.Combine(_tempDir, "General", "FpRecipe.json"));
    }

    /// <summary>GetFullPath 对不在索引中的 ID 应回退到平铺路径</summary>
    [Fact]
    public void GetFullPath_ForUnindexedRecipe_Should_FallbackToFlatPath()
    {
        // Act
        var fullPath = _sut.GetFullPath("nonexistent");

        // Assert
        fullPath.Should().Be(Path.Combine(_tempDir, "nonexistent.json"));
    }

    /// <summary>ExportAsync 应使用元数据中的分类路径（DisplayName 文件名）</summary>
    [Fact]
    public async Task ExportAsync_Should_Use_FullPath_From_Metadata()
    {
        // Arrange
        var lib = new RecipeLibrary(_tempDir, new StubConfigureSerializer());
        var metadata = new RecipeMetadata { RecipeId = "exp001", DisplayName = "ExpRecipe", Category = "AOI" };
        await lib.CreateAsync(metadata, new List<IConfigure> { new TestConfigure() });

        var targetPath = Path.Combine(_tempDir, "exported_exp001.json");

        // Act
        var result = await lib.ExportAsync("exp001", targetPath);

        // Assert
        result.IsSuccess.Should().BeTrue();
        File.Exists(targetPath).Should().BeTrue();
    }

    /// <summary>同一 Category 内 DisplayName 重复时 CreateAsync 应失败</summary>
    [Fact]
    public async Task CreateAsync_Should_Fail_When_DisplayName_Duplicated_In_Same_Category()
    {
        // Arrange
        var lib = new RecipeLibrary(_tempDir, new StubConfigureSerializer());
        var meta1 = new RecipeMetadata { RecipeId = "dup001", DisplayName = "Same Name", Category = "AOI" };
        var meta2 = new RecipeMetadata { RecipeId = "dup002", DisplayName = "Same Name", Category = "AOI" };
        await lib.CreateAsync(meta1, new List<IConfigure> { new TestConfigure() });

        // Act
        var result = await lib.CreateAsync(meta2, new List<IConfigure> { new TestConfigure() });

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("已存在");
    }

    /// <summary>UpdateMetadataAsync 修改 DisplayName 时应重命名数据文件并更新 RelativePath</summary>
    [Fact]
    public async Task UpdateMetadataAsync_Should_Rename_File_When_DisplayName_Changes()
    {
        // Arrange
        var lib = new RecipeLibrary(_tempDir, new StubConfigureSerializer());
        var meta = new RecipeMetadata { RecipeId = "rn001", DisplayName = "OldName", Category = "AOI" };
        await lib.CreateAsync(meta, new List<IConfigure> { new TestConfigure() });
        var oldFile = Path.Combine(_tempDir, "AOI", "OldName.json");
        File.Exists(oldFile).Should().BeTrue();

        // Act
        var result = await lib.UpdateMetadataAsync("rn001", m => m.DisplayName = "NewName");

        // Assert
        result.IsSuccess.Should().BeTrue();
        File.Exists(oldFile).Should().BeFalse();
        File.Exists(Path.Combine(_tempDir, "AOI", "NewName.json")).Should().BeTrue();
        lib.AllRecipes.First(m => m.RecipeId == "rn001").RelativePath
            .Should().Be(Path.Combine("AOI", "NewName.json"));
    }

    /// <summary>FindByDisplayName 应按名称（大小写不敏感）返回匹配配方</summary>
    [Fact]
    public async Task FindByDisplayName_Should_Return_Matching_Recipe()
    {
        // Arrange
        var lib = new RecipeLibrary(_tempDir, new StubConfigureSerializer());
        await lib.CreateAsync(new RecipeMetadata { RecipeId = "fn001", DisplayName = "AOI Recipe", Category = "AOI" },
            new List<IConfigure> { new TestConfigure() });
        await lib.CreateAsync(new RecipeMetadata { RecipeId = "fn002", DisplayName = "AVI Recipe", Category = "AVI" },
            new List<IConfigure> { new TestConfigure() });

        // Act
        var results = lib.FindByDisplayName("aoi recipe");

        // Assert
        results.Should().HaveCount(1);
        results[0].RecipeId.Should().Be("fn001");
    }

    /// <summary>FindByDisplayName 带 category 参数时应仅在该分类下查找</summary>
    [Fact]
    public async Task FindByDisplayName_WithCategory_Should_Filter_By_Category()
    {
        // Arrange
        var lib = new RecipeLibrary(_tempDir, new StubConfigureSerializer());
        await lib.CreateAsync(new RecipeMetadata { RecipeId = "fc001", DisplayName = "Main", Category = "AOI" },
            new List<IConfigure> { new TestConfigure() });
        await lib.CreateAsync(new RecipeMetadata { RecipeId = "fc002", DisplayName = "Main", Category = "AVI" },
            new List<IConfigure> { new TestConfigure() });

        // Act
        var aoi = lib.FindByDisplayName("Main", "AOI");
        var avi = lib.FindByDisplayName("Main", "AVI");

        // Assert
        aoi.Should().HaveCount(1).And.Contain(m => m.RecipeId == "fc001");
        avi.Should().HaveCount(1).And.Contain(m => m.RecipeId == "fc002");
    }

    // ── Stub helpers ───────────────────────────────────────────────────────

    /// <summary>最简 IConfigureSerializer 桩：直接写空 JSON 文件</summary>
    private sealed class StubConfigureSerializer : IConfigureSerializer
    {
        public Task<RecordResult<SerializationReport>> SerializeAllAsync(
            string filePath, IReadOnlyList<IConfigure> sections, CancellationToken ct = default)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            File.WriteAllText(filePath, "{}");
            return Task.FromResult(RecordResult<SerializationReport>.CreateSuccess(
                new SerializationReport { Success = true }));
        }

        public Task<RecordResult<DeserializationReport>> DeserializeAllAsync(
            string filePath, CancellationToken ct = default) =>
            Task.FromResult(RecordResult<DeserializationReport>.CreateFailed("stub"));

        public Task<RecordResult> SerializeOneAsync(
            string filePath, IConfigure section, CancellationToken ct = default) =>
            Task.FromResult(RecordResult.CreateSuccess());

        public Task<RecordResult<IConfigure>> DeserializeOneAsync(
            string filePath, Type expectedType, CancellationToken ct = default) =>
            Task.FromResult(RecordResult<IConfigure>.CreateFailed("stub"));

        public void RegisterType(Type type) { }
        public void RegisterTypes(IEnumerable<Type> types) { }
    }
}

