using Avalonia.ReactiveUI;
using CNS.Core.Configuration.Demo.ViewModels;

namespace CNS.Core.Configuration.Demo.Views;

/// <summary>
/// Base 配置页面
/// </summary>
public partial class BaseConfigView : ReactiveUserControl<BaseConfigViewModel>
{
    /// <summary>初始化视图组件。</summary>
    public BaseConfigView()
    {
        InitializeComponent();
    }
}
