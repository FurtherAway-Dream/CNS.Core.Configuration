using Avalonia.Controls;
using Avalonia.Controls.Templates;
using ReactiveUI;

namespace CNS.Core.Configuration.Demo.Services;

/// <summary>
/// ViewLocator — 按命名约定将 ViewModel 映射到 View
/// </summary>
/// <remarks>
/// 约定：XxxViewModel → XxxView（命名空间 ViewModels → Views）
/// </remarks>
public sealed class ViewLocator : IDataTemplate
{
    /// <inheritdoc />
    public Control? Build(object? data)
    {
        if (data is null) return null;

        var vmTypeName = data.GetType().FullName!;
        var viewTypeName = vmTypeName
            .Replace("ViewModels", "Views")
            .Replace("ViewModel", "View");

        var viewType = Type.GetType(viewTypeName);
        if (viewType != null)
        {
            return (Control)Activator.CreateInstance(viewType)!;
        }

        return new TextBlock { Text = $"未找到视图: {viewTypeName}" };
    }

    /// <inheritdoc />
    public bool Match(object? data) => data is ReactiveObject;
}
