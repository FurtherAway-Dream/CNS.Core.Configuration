using System.ComponentModel;
using System.Reflection;
using System.Text.Json.Serialization;
using Chase.Core.Configuration.Base;
using Chase.Core.Configuration.Models.Attributes;
using Chase.Core.Configuration.Serialization;
using Chase.Core.Configuration.Tests.TestHelpers;
using FluentAssertions;
using Xunit;

namespace Chase.Core.Configuration.Tests.Serialization;

public sealed class PropertyCacheTests
{
    [Fact]
    public void GetSerializableProperties_ShouldReturnPublicProperties()
    {
        // Arrange
        var type = typeof(TestConfigure);

        // Act
        var properties = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties.Should().NotBeEmpty();
        properties.Should().Contain(p => p.Name == nameof(TestConfigure.Speed));
        properties.Should().Contain(p => p.Name == nameof(TestConfigure.Temperature));
        properties.Should().Contain(p => p.Name == nameof(TestConfigure.Description));
    }

    [Fact]
    public void GetSerializableProperties_ShouldExcludeJsonIgnore()
    {
        // Arrange
        var type = typeof(TestConfigureWithIgnore);

        // Act
        var properties = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties.Should().NotContain(p => p.Name == nameof(TestConfigureWithIgnore.IgnoredProperty));
    }

    [Fact]
    public void GetSerializableProperties_ShouldExcludeConfigureIgnore()
    {
        // Arrange
        var type = typeof(TestConfigure);

        // Act
        var properties = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties.Should().NotContain(p => p.Name == "IsDirty");
        properties.Should().NotContain(p => p.Name == "IsValid");
    }

    [Fact]
    public void GetSerializableProperties_ShouldExcludeInternalStateProperties()
    {
        // Arrange
        var type = typeof(TestConfigure);

        // Act
        var properties = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties.Should().NotContain(p => p.Name == "IsDirty");
        properties.Should().NotContain(p => p.Name == "IsValid");
    }

    [Fact]
    public void GetSerializableProperties_ShouldCacheResults()
    {
        // Arrange
        var type = typeof(TestConfigure);

        // Act
        var properties1 = PropertyCache.GetSerializableProperties(type);
        var properties2 = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties1.Should().BeSameAs(properties2, "结果应该被缓存");
    }

    [Fact]
    public void GetSerializableProperties_ShouldExcludeIndexers()
    {
        // Arrange
        var type = typeof(TestListConfigure);

        // Act
        var properties = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties.Should().NotContain(p => p.GetIndexParameters().Length > 0);
    }

    [Fact]
    public void GetSerializableProperties_ShouldExcludeConfigureItems()
    {
        // Arrange
        var type = typeof(TestCompositeConfigure);

        // Act
        var properties = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties.Should().NotContain(p => p.Name == "Children");
    }

    [Fact]
    public void GetSerializableProperties_ShouldIncludeKey()
    {
        // Arrange
        var type = typeof(TestConfigure);

        // Act
        var properties = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties.Should().Contain(p => p.Name == "Key");
    }

    [Fact]
    public void GetSerializableProperties_ShouldIncludeName()
    {
        // Arrange
        var type = typeof(TestConfigure);

        // Act
        var properties = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties.Should().Contain(p => p.Name == "Name");
    }

    [Fact]
    public void GetSerializableProperties_ShouldIncludeVersion()
    {
        // Arrange
        var type = typeof(TestConfigure);

        // Act
        var properties = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties.Should().Contain(p => p.Name == "Version");
    }

    [Fact]
    public void Clear_ShouldClearCache()
    {
        // Arrange
        var type = typeof(TestConfigure);
        var properties1 = PropertyCache.GetSerializableProperties(type);

        // Act
        PropertyCache.Clear();
        var properties2 = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties1.Should().NotBeSameAs(properties2, "缓存已清除，应重新计算");
    }

    [Fact]
    public void GetSerializableProperties_ShouldExcludeItemType()
    {
        // Arrange
        var type = typeof(TestCompositeConfigure);

        // Act
        var properties = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties.Should().NotContain(p => p.Name == "ItemType");
    }

    [Fact]
    public void GetSerializableProperties_ShouldExcludeChildCount()
    {
        // Arrange
        var type = typeof(TestCompositeConfigure);

        // Act
        var properties = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties.Should().NotContain(p => p.Name == "ChildCount");
    }

    [Fact]
    public void GetSerializableProperties_ShouldExcludeCount()
    {
        // Arrange
        var type = typeof(TestListConfigure);

        // Act
        var properties = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties.Should().NotContain(p => p.Name == "Count");
    }

    [Fact]
    public void GetSerializableProperties_ShouldOnlyIncludeReadableProperties()
    {
        // Arrange
        var type = typeof(TestConfigureWithWriteOnly);

        // Act
        var properties = PropertyCache.GetSerializableProperties(type);

        // Assert
        properties.Should().NotContain(p => p.Name == nameof(TestConfigureWithWriteOnly.WriteOnlyProperty));
    }

    // 测试辅助类
    private sealed class TestConfigureWithIgnore : ConfigureBase
    {
        public int NormalProperty { get; set; }

        [JsonIgnore]
        public int IgnoredProperty { get; set; }
    }

    private sealed class TestConfigureWithWriteOnly : ConfigureBase
    {
        private int _writeOnly;

        public int WriteOnlyProperty
        {
            set => _writeOnly = value;
        }
    }
}
