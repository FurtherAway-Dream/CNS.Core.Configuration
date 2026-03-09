using Avalonia.ReactiveUI;
using CNS.Core.Configuration.Demo.ViewModels;

namespace CNS.Core.Configuration.Demo.Views;

/// <summary>
/// System 配置页面
/// </summary>
public partial class SystemConfigView : ReactiveUserControl<SystemConfigViewModel>
{
    /// <summary>初始化视图组件。</summary>
    public SystemConfigView()
    {
        InitializeComponent();
    }
}
