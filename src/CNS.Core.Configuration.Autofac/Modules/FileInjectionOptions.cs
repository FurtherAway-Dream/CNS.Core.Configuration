namespace CNS.Core.Configuration.Autofac.Modules;

/// <summary>
/// 文件注入模块选项
/// </summary>
public sealed class FileInjectionOptions
{
    /// <summary>配置文件目录列表</summary>
    public List<string> Directories { get; init; } = new();

    /// <summary>文件匹配模式（默认 *.json）</summary>
    public string FilePattern { get; init; } = "*.json";

    /// <summary>是否递归扫描子目录</summary>
    public bool Recursive { get; init; }
}
