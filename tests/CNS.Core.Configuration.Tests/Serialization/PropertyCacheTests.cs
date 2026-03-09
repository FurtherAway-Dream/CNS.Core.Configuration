using System.ComponentModel;
using System.Reflection;
using System.Text.Json.Serialization;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Configuration.Serialization;
using CNS.Core.Configuration.Tests.TestHelpers;
using FluentAssertions;
using Xunit;

namespace CNS.Core.Configuration.Tests.Serialization;

/// <summary>PropertyCache 单元测试</summary>
public sealed class PropertyCacheTests
{
    /// <summary>验证 GetSerializableProperties 返回公共可读属性</summary>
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

    /// <summary>验证标记 JsonIgnore 特性的属性被排除</summary>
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

    /// <summary>验证标记 ConfigureIgnore 特性的属性被排除</summary>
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

    /// <summary>验证内部状态属性（IsDirty、IsValid）被排除</summary>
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

    /// <summary>验证同一类型多次调用返回缓存的同一实例</summary>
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

    /// <summary>验证索引器属性被排除</summary>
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

    /// <summary>验证组合配置的 Children 集合属性被排除</summary>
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

    /// <summary>验证 Key 属性包含在可序列化属性列表中</summary>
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

    /// <summary>验证 Name 属性包含在可序列化属性列表中</summary>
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

    /// <summary>验证 Version 属性包含在可序列化属性列表中</summary>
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

    /// <summary>验证 Clear 方法清除缓存后重新计算属性列表</summary>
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

    /// <summary>验证组合配置的 ItemType 属性被排除</summary>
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

    /// <summary>验证组合配置的 ChildCount 属性被排除</summary>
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

    /// <summary>验证列表配置的 Count 属性被排除</summary>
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

    /// <summary>验证只写属性被排除，仅包含可读属性</summary>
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
