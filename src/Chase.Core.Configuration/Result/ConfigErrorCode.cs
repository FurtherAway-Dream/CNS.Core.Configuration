namespace Chase.Core.Configuration.Result;

/// <summary>配置专用错误码</summary>
public static class ConfigErrorCode
{
    public const long SerializationFailed = 1001;
    public const long DeserializationFailed = 1002;
    public const long TypeNotFound = 1003;
    public const long ValidationFailed = 1004;
    public const long MigrationFailed = 1005;
    public const long BackupFailed = 1006;
    public const long RestoreFailed = 1007;
    public const long RecipeSwitchFailed = 1008;
    public const long RecipeNotFound = 1009;
    public const long AccessDenied = 1010;
    public const long ConfigLocked = 1011;
    public const long FileNotFound = 1012;
    public const long FileCorrupted = 1013;
    public const long EncryptionFailed = 1014;
    public const long SyncFailed = 1015;
    public const long BatchFailed = 1016;
}
