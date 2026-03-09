using Avalonia.ReactiveUI;
using CNS.Core.Configuration.Demo.ViewModels;

namespace CNS.Core.Configuration.Demo.Views;

/// <summary>
/// Recipe 配置页面
/// </summary>
public partial class RecipeConfigView : ReactiveUserControl<RecipeConfigViewModel>
{
    /// <summary>初始化视图组件。</summary>
    public RecipeConfigView()
    {
        InitializeComponent();
    }
}
