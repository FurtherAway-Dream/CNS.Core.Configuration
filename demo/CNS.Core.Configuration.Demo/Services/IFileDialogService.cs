namespace CNS.Core.Configuration.Demo.Services;

/// <summary>
/// 文件选择对话框服务抽象 — 封装平台文件选择器，供 ViewModel 调用。
/// </summary>
public interface IFileDialogService
{
    /// <summary>
    /// 弹出"保存文件"对话框，返回用户选择的路径；取消时返回 null。
    /// </summary>
    /// <param name="defaultFileName">默认文件名（不含路径）。</param>
    /// <param name="suggestedDir">对话框初始打开目录。</param>
    /// <param name="filterName">文件类型描述，如 "JSON 配方文件"。</param>
    /// <param name="extensions">允许的扩展名，如 "json"（不含点号）。</param>
    Task<string?> PickSaveFileAsync(
        string defaultFileName,
        string? suggestedDir = null,
        string filterName = "所有文件",
        params string[] extensions);

    /// <summary>
    /// 弹出"打开文件"对话框，返回用户选择的路径；取消时返回 null。
    /// </summary>
    /// <param name="suggestedDir">对话框初始打开目录。</param>
    /// <param name="filterName">文件类型描述，如 "JSON 配方文件"。</param>
    /// <param name="extensions">允许的扩展名，如 "json"（不含点号）。</param>
    Task<string?> PickOpenFileAsync(
        string? suggestedDir = null,
        string filterName = "所有文件",
        params string[] extensions);
}
