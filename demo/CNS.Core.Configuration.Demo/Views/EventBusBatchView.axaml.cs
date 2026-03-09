using Avalonia.ReactiveUI;
using CNS.Core.Configuration.Demo.ViewModels;

namespace CNS.Core.Configuration.Demo.Views;

/// <summary>
/// Event Bus &amp; Batch 视图
/// </summary>
public partial class EventBusBatchView : ReactiveUserControl<EventBusBatchViewModel>
{
    /// <summary>初始化 EventBusBatchView。</summary>
    public EventBusBatchView()
    {
        InitializeComponent();
    }
}
