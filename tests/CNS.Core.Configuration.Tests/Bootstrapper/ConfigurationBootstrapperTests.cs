using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Bootstrapper;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Recipe;
using CNS.Core.Configuration.Store;
using CNS.Core.Result;
using FluentAssertions;
using Moq;
using Xunit;

namespace CNS.Core.Configuration.Tests.Bootstrapper;

public sealed class ConfigurationBootstrapperTests
{
    [Fact]
    public async Task ShutdownAsync_ShouldSyncContainerSections_BeforeSavingStores()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"CfgBoot_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var serializer = new Mock<IConfigureSerializer>();
            serializer
                .Setup(x => x.SerializeAllAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<IConfigure>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(RecordResult<SerializationReport>.CreateSuccess(new SerializationReport { Success = true }));

            var baseStore = new BaseConfiguration(Path.Combine(tempDir, "base.json"), serializer.Object);
            var recipeStore = new RecipeConfiguration(Path.Combine(tempDir, "recipe.json"), serializer.Object);
            var container = new InMemoryConfigureContainer();
            container.Register(new TestBaseConfigure { Name = "Base-1" });
            container.Register(new TestRecipeConfigure { Name = "Recipe-1" });

            var sut = new ConfigurationBootstrapper(
                baseStore,
                recipeStore,
                new ConfigurationPathOptions { RootDirectory = tempDir },
                configureContainer: container);

            var result = await sut.ShutdownAsync();

            result.IsSuccess.Should().BeTrue();
            baseStore.Sections.Should().ContainSingle(s => s is TestBaseConfigure);
            baseStore.Sections.Should().NotContain(s => s is TestRecipeConfigure);
            recipeStore.Sections.Should().ContainSingle(s => s is TestRecipeConfigure);
            recipeStore.Sections.Should().NotContain(s => s is TestBaseConfigure);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    private sealed class TestBaseConfigure : BaseConfigureBase
    {
        protected override void OnRestoreDefault(object? param) { }
    }

    private sealed class TestRecipeConfigure : RecipeConfigureBase
    {
        protected override void OnRestoreDefault(object? param) { }
    }
}
