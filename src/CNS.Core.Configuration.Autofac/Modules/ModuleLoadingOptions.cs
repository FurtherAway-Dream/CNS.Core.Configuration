namespace CNS.Core.Configuration.Autofac.Modules;

/// <summary>
/// 外部模块加载选项。
/// </summary>
public sealed class ModuleLoadingOptions
{
    /// <summary>是否启用模块加载。</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>加载失败时是否允许跳过并继续。</summary>
    public bool AllowPartialLoad { get; init; }

    /// <summary>模块扫描目录（相对路径基于应用根目录）。</summary>
    public List<string> SearchDirectories { get; init; } = new() { "Modules" };

    /// <summary>允许加载的程序集文件名白名单（例如 CNS.Mapster.dll）。</summary>
    public List<string> Assemblies { get; init; } = new();
}
