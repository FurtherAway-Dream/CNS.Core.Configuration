using CNS.Core.Configuration.Tree;
using CNS.Core.Configuration.Tests.TestHelpers;
using FluentAssertions;
using Xunit;

namespace CNS.Core.Configuration.Tests.Tree;

public sealed class ConfigureTreeBuilderTests
{
    [Fact]
    public void Build_ShouldCreateRecursiveTree_FromCompositeConfigure()
    {
        var root = new TestNestedCompositeConfigure { Name = "Root" };
        root.AddItem(new TestConfigure { Name = "ChildA" });
        root.AddItem(new TestCompositeConfigure { Name = "ChildB" });

        var sut = new ConfigureTreeBuilder();

        var nodes = sut.Build([root]);

        nodes.Should().ContainSingle();
        nodes[0].DisplayName.Should().Be("Root");
        nodes[0].Children.Should().HaveCount(2);
        nodes[0].Children[0].DisplayName.Should().Be("ChildA");
    }
}
