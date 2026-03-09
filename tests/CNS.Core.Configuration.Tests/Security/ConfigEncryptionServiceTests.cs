using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Security;
using FluentAssertions;
using Xunit;

namespace CNS.Core.Configuration.Tests.Security;

/// <summary>
/// ConfigEncryptionService 单元测试
/// </summary>
public sealed class ConfigEncryptionServiceTests
{
    private readonly byte[] _key = new byte[32]; // 256-bit key
    private readonly byte[] _iv = new byte[16];  // 128-bit IV

    /// <summary>
    /// 初始化测试密钥和初始化向量
    /// </summary>
    public ConfigEncryptionServiceTests()
    {
        // 初始化测试密钥和 IV
        for (var i = 0; i < 32; i++) _key[i] = (byte)i;
        for (var i = 0; i < 16; i++) _iv[i] = (byte)(i + 100);
    }

    /// <summary>
    /// 验证加密后再解密应返回原始明文
    /// </summary>
    [Fact]
    public void Encrypt_Then_Decrypt_Should_Return_Original()
    {
        // Arrange
        var sut = new ConfigEncryptionService(_key, _iv);
        var plainText = "SensitivePassword123!@#";

        // Act
        var encrypted = sut.Encrypt(plainText);
        var decrypted = sut.Decrypt(encrypted);

        // Assert
        decrypted.Should().Be(plainText);
    }

    /// <summary>
    /// 验证解密非加密字符串时应原样返回
    /// </summary>
    [Fact]
    public void Decrypt_NonEncrypted_String_Should_Return_AsIs()
    {
        // Arrange
        var sut = new ConfigEncryptionService(_key, _iv);
        var plainText = "NotEncryptedValue";

        // Act
        var result = sut.Decrypt(plainText);

        // Assert
        result.Should().Be(plainText);
    }

    /// <summary>
    /// 验证加密后的字符串应以指定前缀开头
    /// </summary>
    [Fact]
    public void Encrypted_String_Should_Start_With_Prefix()
    {
        // Arrange
        var sut = new ConfigEncryptionService(_key, _iv);
        var plainText = "TestValue";

        // Act
        var encrypted = sut.Encrypt(plainText);

        // Assert
        encrypted.Should().StartWith("$enc:AES256:");
    }

    /// <summary>
    /// 验证完全掩码模式应返回全星号字符串
    /// </summary>
    [Fact]
    public void Mask_With_FullMask_Should_Return_All_Asterisks()
    {
        // Arrange
        var sut = new ConfigEncryptionService(_key, _iv);
        var value = "Password123";

        // Act
        var masked = sut.Mask(value, MaskStyle.FullMask);

        // Assert
        masked.Should().Be("***********");
        masked.Length.Should().Be(value.Length);
    }

    /// <summary>
    /// 验证部分掩码模式应显示首尾各两个字符
    /// </summary>
    [Fact]
    public void Mask_With_PartialMask_Should_Show_First_And_Last_Two_Chars()
    {
        // Arrange
        var sut = new ConfigEncryptionService(_key, _iv);
        var value = "Password123";

        // Act
        var masked = sut.Mask(value, MaskStyle.PartialMask);

        // Assert
        masked.Should().Be("Pa*******23");
    }

    /// <summary>
    /// 验证部分掩码模式对短字符串应返回全星号
    /// </summary>
    [Fact]
    public void Mask_With_PartialMask_Short_String_Should_Return_All_Asterisks()
    {
        // Arrange
        var sut = new ConfigEncryptionService(_key, _iv);
        var value = "abc";

        // Act
        var masked = sut.Mask(value, MaskStyle.PartialMask);

        // Assert
        masked.Should().Be("***");
    }

    /// <summary>
    /// 验证哈希显示模式应返回 SHA256 前缀的掩码值
    /// </summary>
    [Fact]
    public void Mask_With_HashDisplay_Should_Return_SHA256_Prefix()
    {
        // Arrange
        var sut = new ConfigEncryptionService(_key, _iv);
        var value = "SensitiveData";

        // Act
        var masked = sut.Mask(value, MaskStyle.HashDisplay);

        // Assert
        masked.Should().StartWith("SHA256:");
        masked.Length.Should().Be(23); // "SHA256:" + 16 hex chars
    }

    /// <summary>
    /// 验证使用无效密钥长度构造时应抛出异常
    /// </summary>
    [Fact]
    public void Constructor_With_Invalid_Key_Length_Should_Throw()
    {
        // Arrange
        var invalidKey = new byte[16]; // 应该是 32 字节

        // Act
        var act = () => new ConfigEncryptionService(invalidKey, _iv);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*密钥必须为 32 字节*");
    }

    /// <summary>
    /// 验证使用无效 IV 长度构造时应抛出异常
    /// </summary>
    [Fact]
    public void Constructor_With_Invalid_IV_Length_Should_Throw()
    {
        // Arrange
        var invalidIv = new byte[8]; // 应该是 16 字节

        // Act
        var act = () => new ConfigEncryptionService(_key, invalidIv);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*IV 必须为 16 字节*");
    }

    /// <summary>
    /// 验证对空字符串进行掩码时应返回空字符串
    /// </summary>
    [Fact]
    public void Mask_Empty_String_Should_Return_Empty()
    {
        // Arrange
        var sut = new ConfigEncryptionService(_key, _iv);

        // Act
        var masked = sut.Mask(string.Empty, MaskStyle.FullMask);

        // Assert
        masked.Should().BeEmpty();
    }

    /// <summary>
    /// 验证不同掩码样式的参数化测试
    /// </summary>
    /// <param name="value">待掩码的原始值</param>
    /// <param name="style">掩码样式</param>
    /// <param name="expected">期望的掩码结果</param>
    [Theory]
    [InlineData("Test123", MaskStyle.FullMask, "*******")]
    [InlineData("Test123", MaskStyle.PartialMask, "Te***23")]
    public void Mask_Various_Styles_Should_Work(string value, MaskStyle style, string expected)
    {
        // Arrange
        var sut = new ConfigEncryptionService(_key, _iv);

        // Act
        var masked = sut.Mask(value, style);

        // Assert
        masked.Should().Be(expected);
    }
}
