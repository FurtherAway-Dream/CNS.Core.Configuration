using Chase.Core.Configuration.ChangeDetection;
using Chase.Core.Configuration.Tests.TestHelpers;
using FluentAssertions;
using Xunit;

namespace Chase.Core.Configuration.Tests.ChangeDetection;

/// <summary>
/// ConfigUndoRedoService 单元测试
/// </summary>
public sealed class ConfigUndoRedoServiceTests
{
    [Fact]
    public void RecordChange_Should_Add_To_Undo_Stack()
    {
        // Arrange
        var sut = new ConfigUndoRedoService();
        var config = new TestConfigure();

        // Act
        sut.RecordChange(config, nameof(TestConfigure.Speed), 100, 200);

        // Assert
        sut.CanUndo.Should().BeTrue();
        sut.UndoStackDepth.Should().Be(1);
    }

    [Fact]
    public void Undo_Should_Reverse_Last_Change()
    {
        // Arrange
        var sut = new ConfigUndoRedoService();
        var config = new TestConfigure { Speed = 100 };

        // Act
        config.Speed = 200;
        sut.RecordChange(config, nameof(TestConfigure.Speed), 100, 200);
        sut.Undo();

        // Assert
        config.Speed.Should().Be(100);
    }

    [Fact]
    public void Redo_Should_Reapply_Undone_Change()
    {
        // Arrange
        var sut = new ConfigUndoRedoService();
        var config = new TestConfigure { Speed = 100 };

        // Act
        config.Speed = 200;
        sut.RecordChange(config, nameof(TestConfigure.Speed), 100, 200);
        sut.Undo();
        sut.Redo();

        // Assert
        config.Speed.Should().Be(200);
    }

    [Fact]
    public void ClearHistory_Should_Empty_Stacks()
    {
        // Arrange
        var sut = new ConfigUndoRedoService();
        var config = new TestConfigure();
        sut.RecordChange(config, nameof(TestConfigure.Speed), 100, 200);
        sut.RecordChange(config, nameof(TestConfigure.Speed), 200, 300);

        // Act
        sut.ClearHistory();

        // Assert
        sut.CanUndo.Should().BeFalse();
        sut.CanRedo.Should().BeFalse();
        sut.UndoStackDepth.Should().Be(0);
    }

    [Fact]
    public void CanUndo_Should_Reflect_State()
    {
        // Arrange
        var sut = new ConfigUndoRedoService();
        var config = new TestConfigure();

        // Act & Assert
        sut.CanUndo.Should().BeFalse();

        sut.RecordChange(config, nameof(TestConfigure.Speed), 100, 200);
        sut.CanUndo.Should().BeTrue();

        sut.Undo();
        sut.CanUndo.Should().BeFalse();
    }

    [Fact]
    public void CanRedo_Should_Reflect_State()
    {
        // Arrange
        var sut = new ConfigUndoRedoService();
        var config = new TestConfigure();

        // Act & Assert
        sut.CanRedo.Should().BeFalse();

        sut.RecordChange(config, nameof(TestConfigure.Speed), 100, 200);
        sut.CanRedo.Should().BeFalse();

        sut.Undo();
        sut.CanRedo.Should().BeTrue();

        sut.Redo();
        sut.CanRedo.Should().BeFalse();
    }

    [Fact]
    public void Stack_Depth_Limit_Should_Remove_Oldest()
    {
        // Arrange
        var maxDepth = 5;
        var sut = new ConfigUndoRedoService(maxDepth);
        var config = new TestConfigure();

        // Act
        for (var i = 0; i < 10; i++)
        {
            sut.RecordChange(config, nameof(TestConfigure.Speed), i * 10, (i + 1) * 10);
        }

        // Assert
        sut.UndoStackDepth.Should().Be(maxDepth);
    }

    [Fact]
    public void New_Change_Should_Clear_Redo_Stack()
    {
        // Arrange
        var sut = new ConfigUndoRedoService();
        var config = new TestConfigure();

        // Act
        sut.RecordChange(config, nameof(TestConfigure.Speed), 100, 200);
        sut.Undo();
        sut.CanRedo.Should().BeTrue();

        sut.RecordChange(config, nameof(TestConfigure.Speed), 100, 300);

        // Assert
        sut.CanRedo.Should().BeFalse();
    }

    [Fact]
    public void Undo_When_Empty_Should_Not_Throw()
    {
        // Arrange
        var sut = new ConfigUndoRedoService();

        // Act
        var act = () => sut.Undo();

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Redo_When_Empty_Should_Not_Throw()
    {
        // Arrange
        var sut = new ConfigUndoRedoService();

        // Act
        var act = () => sut.Redo();

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Multiple_Undo_Redo_Should_Work()
    {
        // Arrange
        var sut = new ConfigUndoRedoService();
        var config = new TestConfigure { Speed = 100 };

        // Act
        config.Speed = 200;
        sut.RecordChange(config, nameof(TestConfigure.Speed), 100, 200);

        config.Speed = 300;
        sut.RecordChange(config, nameof(TestConfigure.Speed), 200, 300);

        sut.Undo(); // 300 -> 200
        sut.Undo(); // 200 -> 100

        // Assert
        config.Speed.Should().Be(100);

        sut.Redo(); // 100 -> 200
        config.Speed.Should().Be(200);

        sut.Redo(); // 200 -> 300
        config.Speed.Should().Be(300);
    }

    [Fact]
    public void Undo_Redo_With_Different_Properties_Should_Work()
    {
        // Arrange
        var sut = new ConfigUndoRedoService();
        var config = new TestConfigure { Speed = 100, Temperature = 25.0 };

        // Act
        config.Speed = 200;
        sut.RecordChange(config, nameof(TestConfigure.Speed), 100, 200);

        config.Temperature = 30.0;
        sut.RecordChange(config, nameof(TestConfigure.Temperature), 25.0, 30.0);

        sut.Undo(); // Temperature: 30 -> 25
        sut.Undo(); // Speed: 200 -> 100

        // Assert
        config.Speed.Should().Be(100);
        config.Temperature.Should().Be(25.0);
    }
}
