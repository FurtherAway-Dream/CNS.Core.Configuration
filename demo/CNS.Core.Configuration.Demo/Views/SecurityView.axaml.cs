using Avalonia.ReactiveUI;
using CNS.Core.Configuration.Demo.ViewModels;

namespace CNS.Core.Configuration.Demo.Views;

/// <summary>
/// Security &amp; Access 视图
/// </summary>
public partial class SecurityView : ReactiveUserControl<SecurityViewModel>
{
    /// <summary>初始化 SecurityView。</summary>
    public SecurityView()
    {
        InitializeComponent();
    }
}
