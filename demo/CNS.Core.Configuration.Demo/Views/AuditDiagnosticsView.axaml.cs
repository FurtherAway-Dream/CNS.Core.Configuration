using Avalonia.ReactiveUI;
using CNS.Core.Configuration.Demo.ViewModels;

namespace CNS.Core.Configuration.Demo.Views;

/// <summary>
/// Audit &amp; Diagnostics 视图
/// </summary>
public partial class AuditDiagnosticsView : ReactiveUserControl<AuditDiagnosticsViewModel>
{
    /// <summary>初始化 AuditDiagnosticsView。</summary>
    public AuditDiagnosticsView()
    {
        InitializeComponent();
    }
}
