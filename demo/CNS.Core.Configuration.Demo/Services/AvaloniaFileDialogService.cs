using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace CNS.Core.Configuration.Demo.Services;

/// <summary>
/// 基于 Avalonia StorageProvider 的文件选择对话框服务实现。
/// 通过 <see cref="IClassicDesktopStyleApplicationLifetime.MainWindow"/> 获取 TopLevel，
/// 再调用 StorageProvider 弹出系统原生文件选择器。
/// </summary>
public sealed class AvaloniaFileDialogService : IFileDialogService
{
    /// <inheritdoc />
    public async Task<string?> PickSaveFileAsync(
        string defaultFileName,
        string? suggestedDir = null,
        string filterName = "所有文件",
        params string[] extensions)
    {
        var provider = GetStorageProvider();
        if (provider == null) return null;

        var options = new FilePickerSaveOptions
        {
            Title = "导出配方",
            SuggestedFileName = defaultFileName,
            FileTypeChoices = BuildFileTypes(filterName, extensions),
            SuggestedStartLocation = await GetFolderAsync(provider, suggestedDir),
        };

        var result = await provider.SaveFilePickerAsync(options);
        return result?.TryGetLocalPath();
    }

    /// <inheritdoc />
    public async Task<string?> PickOpenFileAsync(
        string? suggestedDir = null,
        string filterName = "所有文件",
        params string[] extensions)
    {
        var provider = GetStorageProvider();
        if (provider == null) return null;

        var options = new FilePickerOpenOptions
        {
            Title = "导入配方",
            AllowMultiple = false,
            FileTypeFilter = BuildFileTypes(filterName, extensions),
            SuggestedStartLocation = await GetFolderAsync(provider, suggestedDir),
        };

        var results = await provider.OpenFilePickerAsync(options);
        return results.Count > 0 ? results[0].TryGetLocalPath() : null;
    }

    private static IStorageProvider? GetStorageProvider()
    {
        var lifetime = Application.Current?.ApplicationLifetime
            as IClassicDesktopStyleApplicationLifetime;
        var window = lifetime?.MainWindow;
        return window is not null ? TopLevel.GetTopLevel(window)?.StorageProvider : null;
    }

    private static async Task<IStorageFolder?> GetFolderAsync(
        IStorageProvider provider, string? path)
    {
        if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
            return null;
        return await provider.TryGetFolderFromPathAsync(path);
    }

    private static FilePickerFileType[] BuildFileTypes(string filterName, string[] extensions)
    {
        if (extensions.Length == 0)
            return [new FilePickerFileType("所有文件") { Patterns = ["*.*"] }];

        var patterns = extensions.Select(e => e.StartsWith('.') ? $"*{e}" : $"*.{e}").ToArray();
        return [new FilePickerFileType(filterName) { Patterns = patterns }];
    }
}
