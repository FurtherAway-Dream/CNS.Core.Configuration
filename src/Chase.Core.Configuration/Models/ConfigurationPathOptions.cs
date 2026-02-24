namespace Chase.Core.Configuration.Models;

/// <summary>配置路径选项（不可变）</summary>
public sealed class ConfigurationPathOptions
{
    /// <summary>根目录</summary>
    public required string RootDirectory { get; init; }

    /// <summary>文件扩展名</summary>
    public string FileExtension { get; init; } = ".json";

    /// <summary>System 配置路径</summary>
    public string SystemPath => Path.Combine(RootDirectory, "system");

    /// <summary>Base 配置路径</summary>
    public string BasePath => Path.Combine(RootDirectory, "base");

    /// <summary>Recipe 配置路径</summary>
    public string RecipePath => Path.Combine(RootDirectory, "recipes");

    /// <summary>备份路径</summary>
    public string BackupPath => Path.Combine(RootDirectory, "backup");

    /// <summary>历史路径</summary>
    public string HistoryPath => Path.Combine(RootDirectory, "history");

    /// <summary>工作区文件</summary>
    public string WorkingFile => Path.Combine(RecipePath, $"_working{FileExtension}");

    /// <summary>创建默认选项</summary>
    public static ConfigurationPathOptions CreateDefault() => new() { RootDirectory = Path.Combine(".", "Config") };
}
