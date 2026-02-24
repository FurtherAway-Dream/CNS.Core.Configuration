using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Security;
using FluentAssertions;
using Xunit;

namespace Chase.Core.Configuration.Tests.Security;

/// <summary>
/// ConfigEncryptionService 单元测试
/// </summary>
public sealed class ConfigEncryptionServiceTests
{
    private readonly byte[] _key = new byte[32]; // 256-bit key
    private readonly byte[] _iv = new byte[16];  // 128-bit IV

    public ConfigEncryptionServiceTests()
    {
        // 初始化测试密钥和 IV
        for (var i = 0; i < 32; i++) _key[i] = (byte)i;
        for (var i = 0; i < 16; i++) _iv[i] = (byte)(i + 100);
    }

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
