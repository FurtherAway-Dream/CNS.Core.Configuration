namespace CNS.Core.Configuration.Result;

/// <summary>配置专用错误码</summary>
public static class ConfigErrorCode
{
    /// <summary>序列化失败</summary>
    public const long SerializationFailed = 1001;

    /// <summary>反序列化失败</summary>
    public const long DeserializationFailed = 1002;

    /// <summary>类型未找到</summary>
    public const long TypeNotFound = 1003;

    /// <summary>验证失败</summary>
    public const long ValidationFailed = 1004;

    /// <summary>迁移失败</summary>
    public const long MigrationFailed = 1005;

    /// <summary>备份失败</summary>
    public const long BackupFailed = 1006;

    /// <summary>恢复失败</summary>
    public const long RestoreFailed = 1007;

    /// <summary>配方切换失败</summary>
    public const long RecipeSwitchFailed = 1008;

    /// <summary>配方未找到</summary>
    public const long RecipeNotFound = 1009;

    /// <summary>访问被拒绝</summary>
    public const long AccessDenied = 1010;

    /// <summary>配置已锁定</summary>
    public const long ConfigLocked = 1011;

    /// <summary>文件未找到</summary>
    public const long FileNotFound = 1012;

    /// <summary>文件已损坏</summary>
    public const long FileCorrupted = 1013;

    /// <summary>加密失败</summary>
    public const long EncryptionFailed = 1014;

    /// <summary>同步失败</summary>
    public const long SyncFailed = 1015;

    /// <summary>批量操作失败</summary>
    public const long BatchFailed = 1016;
}
