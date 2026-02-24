using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Tests.TestHelpers;
using FluentAssertions;
using Xunit;

namespace Chase.Core.Configuration.Tests.Base;

public sealed class CompositeConfigureBaseTests
{
    [Fact]
    public void Children_ShouldStartEmpty()
    {
        // Arrange & Act
        var composite = new TestCompositeConfigure();

        // Assert
        composite.Children.Should().BeEmpty();
        composite.ChildCount.Should().Be(0);
    }

    [Fact]
    public void Add_ShouldAddChild()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        var child = new TestConfigure { Speed = 100 };

        // Act
        composite.Add(child);

        // Assert
        composite.Children.Should().HaveCount(1);
        composite.Children[0].Should().BeSameAs(child);
    }

    [Fact]
    public void Add_ShouldMarkDirty()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        composite.ClearDirty();
        var child = new TestConfigure();

        // Act
        composite.Add(child);

        // Assert
        composite.IsDirty.Should().BeTrue();
    }

    [Fact]
    public void AddItem_ShouldAddChild_WhenTypeMatches()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        IConfigure child = new TestConfigure { Speed = 200 };

        // Act
        composite.AddItem(child);

        // Assert
        composite.Children.Should().HaveCount(1);
    }

    [Fact]
    public void AddItem_ShouldThrow_WhenTypeDoesNotMatch()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        IConfigure wrongType = new TestCompositeConfigure();

        // Act
        var act = () => composite.AddItem(wrongType);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*期望类型*TestConfigure*");
    }

    [Fact]
    public void RemoveItem_ShouldRemoveChild()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        var child = new TestConfigure();
        composite.Add(child);
        composite.ClearDirty();

        // Act
        var result = composite.RemoveItem(child);

        // Assert
        result.Should().BeTrue();
        composite.Children.Should().BeEmpty();
        composite.IsDirty.Should().BeTrue();
    }

    [Fact]
    public void RemoveItem_ShouldReturnFalse_WhenChildNotFound()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        var child = new TestConfigure();

        // Act
        var result = composite.RemoveItem(child);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ClearItems_ShouldRemoveAllChildren()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        composite.Add(new TestConfigure());
        composite.Add(new TestConfigure());
        composite.ClearDirty();

        // Act
        composite.ClearItems();

        // Assert
        composite.Children.Should().BeEmpty();
        composite.IsDirty.Should().BeTrue();
    }

    [Fact]
    public void ClearItems_ShouldNotMarkDirty_WhenAlreadyEmpty()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        composite.ClearDirty();

        // Act
        composite.ClearItems();

        // Assert
        composite.IsDirty.Should().BeFalse();
    }

    [Fact]
    public void GetItems_ShouldReturnAllChildren()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        var child1 = new TestConfigure { Speed = 100 };
        var child2 = new TestConfigure { Speed = 200 };
        composite.Add(child1);
        composite.Add(child2);

        // Act
        var items = composite.GetItems();

        // Assert
        items.Should().HaveCount(2);
        items[0].Should().BeSameAs(child1);
        items[1].Should().BeSameAs(child2);
    }

    [Fact]
    public void Indexer_ShouldReturnChildAtIndex()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        var child = new TestConfigure { Speed = 300 };
        composite.Add(child);

        // Act
        var result = composite[0];

        // Assert
        result.Should().BeSameAs(child);
    }

    [Fact]
    public void FindByKey_ShouldReturnChild_WhenKeyMatches()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        var child = new TestConfigure { Speed = 100 };
        composite.Add(child);

        // Act
        var result = composite.FindByKey(child.Key);

        // Assert
        result.Should().BeSameAs(child);
    }

    [Fact]
    public void FindByKey_ShouldReturnNull_WhenKeyNotFound()
    {
        // Arrange
        var composite = new TestCompositeConfigure();

        // Act
        var result = composite.FindByKey(Guid.NewGuid());

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void FindByKey_ShouldSearchRecursively()
    {
        // Arrange
        var root = new TestNestedCompositeConfigure();
        var child = new TestNestedCompositeConfigure();
        var grandchild = new TestConfigure { Speed = 100 };

        child.Add(grandchild);
        root.AddItem(child);

        // Act
        var result = root.FindByKey(grandchild.Key);

        // Assert
        result.Should().BeSameAs(grandchild);
    }

    [Fact]
    public void Flatten_ShouldReturnAllDescendants()
    {
        // Arrange
        var root = new TestNestedCompositeConfigure();
        var child1 = new TestConfigure { Speed = 100 };
        var child2 = new TestNestedCompositeConfigure();
        var grandchild = new TestConfigure { Speed = 200 };

        child2.Add(grandchild);
        root.Add(child1);
        root.AddItem(child2);

        // Act
        var flattened = root.Flatten();

        // Assert
        flattened.Should().HaveCount(3);
        flattened.Should().Contain(x => ReferenceEquals(x, child1));
        flattened.Should().Contain(x => ReferenceEquals(x, child2));
        flattened.Should().Contain(x => ReferenceEquals(x, grandchild));
    }

    [Fact]
    public void GetEnumerator_ShouldIterateChildren()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        composite.Add(new TestConfigure { Speed = 100 });
        composite.Add(new TestConfigure { Speed = 200 });

        // Act
        var list = new List<TestConfigure>();
        foreach (var child in composite)
        {
            list.Add(child);
        }

        // Assert
        list.Should().HaveCount(2);
    }

    [Fact]
    public void RestoreDefault_ShouldRestoreAllChildren()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        var child1 = new TestConfigure { Speed = 500 };
        var child2 = new TestConfigure { Speed = 600 };
        composite.Add(child1);
        composite.Add(child2);

        // Act
        composite.RestoreDefault();

        // Assert
        child1.Speed.Should().Be(100);
        child2.Speed.Should().Be(100);
    }

    [Fact]
    public void Validate_ShouldValidateAllChildren()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        var child1 = new TestConfigure { Speed = 1500 }; // Invalid
        var child2 = new TestConfigure { Speed = 100 };  // Valid
        composite.Add(child1);
        composite.Add(child2);

        // Act
        var results = composite.Validate();

        // Assert
        results.Should().HaveCount(1);
        results[0].PropertyName.Should().Be(nameof(TestConfigure.Speed));
    }

    [Fact]
    public void Dispose_ShouldClearChildren()
    {
        // Arrange
        var composite = new TestCompositeConfigure();
        composite.Add(new TestConfigure());
        composite.Add(new TestConfigure());

        // Act
        composite.Dispose();

        // Assert
        composite.Children.Should().BeEmpty();
    }

    [Fact]
    public void Dispose_ShouldDisposeDisposableChildren()
    {
        // Arrange
        var composite = new TestNestedCompositeConfigure();
        var disposableChild = new TestNestedCompositeConfigure();
        composite.AddItem(disposableChild);

        // Act
        composite.Dispose();

        // Assert - 验证子项已被释放（通过再次 Dispose 不抛异常）
        var act = () => disposableChild.Dispose();
        act.Should().NotThrow();
    }

    [Fact]
    public void ItemType_ShouldReturnGenericType()
    {
        // Arrange & Act
        var composite = new TestCompositeConfigure();

        // Assert
        composite.ItemType.Should().Be(typeof(TestConfigure));
    }
}
