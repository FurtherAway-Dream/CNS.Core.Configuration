using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Diagnostics;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Tests.TestHelpers;
using FluentAssertions;
using Moq;
using Xunit;

namespace Chase.Core.Configuration.Tests.Diagnostics;

/// <summary>
/// ConfigDiagnostics 单元测试
/// </summary>
public sealed class ConfigDiagnosticsTests
{
    [Fact]
    public void GetHealthReport_Should_Return_Correct_Counts()
    {
        // Arrange
        var mockContainer = new Mock<IConfigureContainer>();
        var sections = new List<IConfigure>
        {
            new TestConfigure(),
            new TestConfigure(),
            new TestConfigure()
        };
        mockContainer.Setup(c => c.Sections).Returns(sections);

        var sut = new ConfigDiagnostics(mockContainer.Object);

        // Act
        var report = sut.GetHealthReport();

        // Assert
        report.TotalSections.Should().Be(3);
        report.IsHealthy.Should().BeTrue();
        report.Uptime.Should().BeGreaterThan(TimeSpan.Zero);
    }

    [Fact]
    public void RecordLoad_Should_Increment_Counter()
    {
        // Arrange
        var mockContainer = new Mock<IConfigureContainer>();
        mockContainer.Setup(c => c.Sections).Returns(new List<IConfigure>());
        var sut = new ConfigDiagnostics(mockContainer.Object);

        // Act
        sut.RecordLoad();
        sut.RecordLoad();
        sut.RecordLoad();

        var metrics = sut.GetPerformanceMetrics();

        // Assert
        metrics.LoadCount.Should().Be(3);
    }

    [Fact]
    public void RecordSave_Should_Increment_Counter()
    {
        // Arrange
        var mockContainer = new Mock<IConfigureContainer>();
        mockContainer.Setup(c => c.Sections).Returns(new List<IConfigure>());
        var sut = new ConfigDiagnostics(mockContainer.Object);

        // Act
        sut.RecordSave();
        sut.RecordSave();

        var metrics = sut.GetPerformanceMetrics();

        // Assert
        metrics.SaveCount.Should().Be(2);
    }

    [Fact]
    public void GetPerformanceMetrics_Should_Return_Metrics()
    {
        // Arrange
        var mockContainer = new Mock<IConfigureContainer>();
        mockContainer.Setup(c => c.Sections).Returns(new List<IConfigure>());
        var sut = new ConfigDiagnostics(mockContainer.Object);

        sut.RecordLoad();
        sut.RecordSave();

        // Act
        var metrics = sut.GetPerformanceMetrics();

        // Assert
        metrics.LoadCount.Should().Be(1);
        metrics.SaveCount.Should().Be(1);
        metrics.Uptime.Should().BeGreaterThan(TimeSpan.Zero);
    }

    [Fact]
    public void RecordChange_And_GetRecentChanges_Should_Work()
    {
        // Arrange
        var mockContainer = new Mock<IConfigureContainer>();
        mockContainer.Setup(c => c.Sections).Returns(new List<IConfigure>());
        var sut = new ConfigDiagnostics(mockContainer.Object);

        var diff1 = new ConfigDifference
        {
            SectionName = "Section1",
            PropertyPath = "Prop1",
            DiffType = DifferenceType.Modified,
            OldValue = 100,
            NewValue = 200
        };

        var diff2 = new ConfigDifference
        {
            SectionName = "Section2",
            PropertyPath = "Prop2",
            DiffType = DifferenceType.Added,
            NewValue = "test"
        };

        // Act
        sut.RecordChange(diff1);
        sut.RecordChange(diff2);

        var changes = sut.GetRecentChanges(10);

        // Assert
        changes.Should().HaveCount(2);
        changes.Should().Contain(diff1);
        changes.Should().Contain(diff2);
    }

    [Fact]
    public void GetRecentChanges_Should_Respect_Count_Limit()
    {
        // Arrange
        var mockContainer = new Mock<IConfigureContainer>();
        mockContainer.Setup(c => c.Sections).Returns(new List<IConfigure>());
        var sut = new ConfigDiagnostics(mockContainer.Object);

        // Act - 记录 10 个变更
        for (var i = 0; i < 10; i++)
        {
            sut.RecordChange(new ConfigDifference
            {
                SectionName = $"Section{i}",
                PropertyPath = "Prop",
                DiffType = DifferenceType.Modified
            });
        }

        var changes = sut.GetRecentChanges(5);

        // Assert
        changes.Should().HaveCount(5);
    }

    [Fact]
    public void RecordChange_Should_Limit_To_200_Entries()
    {
        // Arrange
        var mockContainer = new Mock<IConfigureContainer>();
        mockContainer.Setup(c => c.Sections).Returns(new List<IConfigure>());
        var sut = new ConfigDiagnostics(mockContainer.Object);

        // Act - 记录 250 个变更
        for (var i = 0; i < 250; i++)
        {
            sut.RecordChange(new ConfigDifference
            {
                SectionName = $"Section{i}",
                PropertyPath = "Prop",
                DiffType = DifferenceType.Modified
            });
        }

        var changes = sut.GetRecentChanges(300);

        // Assert
        changes.Should().HaveCount(200); // 最多保留 200 条
    }

    [Fact]
    public void GetRecentChanges_Should_Return_Most_Recent()
    {
        // Arrange
        var mockContainer = new Mock<IConfigureContainer>();
        mockContainer.Setup(c => c.Sections).Returns(new List<IConfigure>());
        var sut = new ConfigDiagnostics(mockContainer.Object);

        var diff1 = new ConfigDifference { SectionName = "First", PropertyPath = "P", DiffType = DifferenceType.Modified };
        var diff2 = new ConfigDifference { SectionName = "Second", PropertyPath = "P", DiffType = DifferenceType.Modified };
        var diff3 = new ConfigDifference { SectionName = "Third", PropertyPath = "P", DiffType = DifferenceType.Modified };

        // Act
        sut.RecordChange(diff1);
        sut.RecordChange(diff2);
        sut.RecordChange(diff3);

        var changes = sut.GetRecentChanges(2);

        // Assert
        changes.Should().HaveCount(2);
        changes[0].Should().Be(diff2); // 倒数第二个
        changes[1].Should().Be(diff3); // 最后一个
    }

    [Fact]
    public void GetHealthReport_Should_Count_Invalid_Sections()
    {
        // Arrange
        var mockContainer = new Mock<IConfigureContainer>();

        var validSection = new Mock<IConfigure>();
        validSection.As<ISelfValidatable>().Setup(v => v.IsValid).Returns(true);

        var invalidSection = new Mock<IConfigure>();
        invalidSection.As<ISelfValidatable>().Setup(v => v.IsValid).Returns(false);

        var sections = new List<IConfigure>
        {
            validSection.Object,
            invalidSection.Object,
            new TestConfigure() // 没有实现 ISelfValidatable
        };

        mockContainer.Setup(c => c.Sections).Returns(sections);
        var sut = new ConfigDiagnostics(mockContainer.Object);

        // Act
        var report = sut.GetHealthReport();

        // Assert
        report.TotalSections.Should().Be(3);
        report.InvalidSections.Should().Be(1);
        report.IsHealthy.Should().BeFalse();
    }

    [Fact]
    public void GetRecentChanges_Empty_Should_Return_Empty_List()
    {
        // Arrange
        var mockContainer = new Mock<IConfigureContainer>();
        mockContainer.Setup(c => c.Sections).Returns(new List<IConfigure>());
        var sut = new ConfigDiagnostics(mockContainer.Object);

        // Act
        var changes = sut.GetRecentChanges(10);

        // Assert
        changes.Should().BeEmpty();
    }
}
