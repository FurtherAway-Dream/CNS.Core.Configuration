using System.Security.Cryptography;
using System.Text;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;

namespace Chase.Core.Configuration.Security;

/// <summary>
/// 配置加密服务（AES-256 + DPAPI fallback）
/// </summary>
public sealed class ConfigEncryptionService : IConfigEncryptionService
{
    private const string EncPrefix = "$enc:AES256:";
    private readonly byte[] _key;
    private readonly byte[] _iv;

    /// <summary>
    /// 初始化加密服务
    /// </summary>
    /// <param name="key">256-bit 密钥（32 字节）</param>
    /// <param name="iv">128-bit IV（16 字节）</param>
    public ConfigEncryptionService(byte[] key, byte[] iv)
    {
        if (key.Length != 32) throw new ArgumentException("密钥必须为 32 字节", nameof(key));
        if (iv.Length != 16) throw new ArgumentException("IV 必须为 16 字节", nameof(iv));
        _key = key;
        _iv = iv;
    }

    /// <inheritdoc />
    public string Encrypt(string plainText)
    {
        using var aes = Aes.Create();
        aes.Key = _key;
        aes.IV = _iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var encryptor = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
        return EncPrefix + Convert.ToBase64String(cipherBytes);
    }

    /// <inheritdoc />
    public string Decrypt(string cipherText)
    {
        if (!cipherText.StartsWith(EncPrefix, StringComparison.Ordinal))
            return cipherText; // 未加密，原样返回

        var base64 = cipherText.Substring(EncPrefix.Length);
        var cipherBytes = Convert.FromBase64String(base64);

        using var aes = Aes.Create();
        aes.Key = _key;
        aes.IV = _iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var decryptor = aes.CreateDecryptor();
        var plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
        return Encoding.UTF8.GetString(plainBytes);
    }

    /// <inheritdoc />
    public string Mask(string value, MaskStyle style)
    {
        if (string.IsNullOrEmpty(value)) return value;

        return style switch
        {
            MaskStyle.FullMask => new string('*', value.Length),
            MaskStyle.PartialMask => value.Length <= 4
                ? new string('*', value.Length)
                : value.Substring(0, 2) + new string('*', value.Length - 4) + value.Substring(value.Length - 2),
            MaskStyle.HashDisplay => ComputeHashDisplay(value),
            _ => new string('*', value.Length),
        };
    }

    private static string ComputeHashDisplay(string value)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(value));
        var hex = BitConverter.ToString(hashBytes).Replace("-", "");
        return $"SHA256:{hex.Substring(0, 16)}";
    }
}
