using Chase.Core.Configuration.Models;
using Chase.Core.Result;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>加密服务</summary>
public interface IConfigEncryptionService
{
    /// <summary>加密</summary>
    string Encrypt(string plainText);

    /// <summary>解密</summary>
    string Decrypt(string cipherText);

    /// <summary>脱敏</summary>
    string Mask(string value, MaskStyle style);
}

/// <summary>配置锁定服务</summary>
public interface IConfigLockService
{
    /// <summary>锁定</summary>
    IDisposable Lock(ConfigurationTier tier, string reason);

    /// <summary>是否已锁定</summary>
    bool IsLocked(ConfigurationTier tier);

    /// <summary>获取锁定信息</summary>
    LockInfo? GetLockInfo(ConfigurationTier tier);
}

/// <summary>跨节依赖验证</summary>
public interface ICrossSectionValidator
{
    /// <summary>验证跨节依赖</summary>
    IReadOnlyList<ValidationResult> ValidateDependencies(IReadOnlyList<IConfigure> sections);
}
