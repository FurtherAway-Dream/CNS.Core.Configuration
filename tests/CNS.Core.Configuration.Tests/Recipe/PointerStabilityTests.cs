using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Recipe;
using CNS.Core.Configuration.Store;
using CNS.Core.Result;
using FluentAssertions;
using Moq;
using Xunit;

namespace CNS.Core.Configuration.Tests.Recipe;

public sealed class PointerStabilityTests
{
    [Fact]
    public async Task BaseLoadAsync_ShouldKeepSameInstance_AndUpdateProperties()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"BasePtr_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var filePath = Path.Combine(tempDir, "base.json");
            await File.WriteAllTextAsync(filePath, "{}");

            var serializer = new Mock<IConfigureSerializer>();
            var target = new TestBaseConfigure { Name = "Updated", Speed = 200 };
            serializer
                .Setup(x => x.DeserializeAllAsync(filePath, It.IsAny<CancellationToken>()))
                .ReturnsAsync(RecordResult<DeserializationReport>.CreateSuccess(new DeserializationReport
                {
                    Success = true,
                    Sections = [target],
                }));

            var store = new BaseConfiguration(filePath, serializer.Object);
            var existing = new TestBaseConfigure { Name = "Before", Speed = 100 };
            store.Register(existing);

            var result = await store.LoadAsync();

            result.IsSuccess.Should().BeTrue();
            var resolved = store.Get<TestBaseConfigure>();
            ReferenceEquals(existing, resolved).Should().BeTrue();
            resolved!.Speed.Should().Be(200);
            resolved.Name.Should().Be("Updated");
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task RecipeSwitchAsync_ShouldKeepSameInstance_AndUpdateProperties()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"RecipePtr_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var filePath = Path.Combine(tempDir, "default.json");
            var targetPath = Path.Combine(tempDir, "recipe_001.json");
            await File.WriteAllTextAsync(targetPath, "{}");

            var serializer = new Mock<IConfigureSerializer>();
            var target = new TestRecipeConfigure { Name = "RecipeUpdated", Speed = 66 };
            serializer
                .Setup(x => x.DeserializeAllAsync(targetPath, It.IsAny<CancellationToken>()))
                .ReturnsAsync(RecordResult<DeserializationReport>.CreateSuccess(new DeserializationReport
                {
                    Success = true,
                    Sections = [target],
                }));

            var store = new RecipeConfiguration(filePath, serializer.Object);
            var existing = new TestRecipeConfigure { Name = "RecipeBefore", Speed = 10 };
            store.Register(existing);

            var result = await store.SwitchAsync("recipe_001");

            result.IsSuccess.Should().BeTrue();
            var resolved = store.Get<TestRecipeConfigure>();
            ReferenceEquals(existing, resolved).Should().BeTrue();
            resolved!.Speed.Should().Be(66);
            resolved.Name.Should().Be("RecipeUpdated");
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    private sealed class TestBaseConfigure : BaseConfigureBase
    {
        public int Speed { get; set; }
        protected override void OnRestoreDefault(object? param) { }
    }

    private sealed class TestRecipeConfigure : RecipeConfigureBase
    {
        public int Speed { get; set; }
        protected override void OnRestoreDefault(object? param) { }
    }
}
