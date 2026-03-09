using ReactiveUI;

namespace CNS.Core.Configuration.Demo.ViewModels;

/// <summary>
/// 主窗口 ViewModel — 持有所有子 ViewModel，通过构造函数注入
/// </summary>
public class MainWindowViewModel : ReactiveObject
{
    private string _statusBarText = "就绪";

    /// <summary>初始化 MainWindowViewModel。</summary>
    public MainWindowViewModel(
        SystemConfigViewModel systemConfigVm,
        BaseConfigViewModel baseConfigVm,
        RecipeConfigViewModel recipeConfigVm,
        SecurityViewModel securityVm,
        AuditDiagnosticsViewModel auditDiagnosticsVm,
        EventBusBatchViewModel eventBusBatchVm,
        FormatBootstrapperViewModel formatBootstrapperVm)
    {
        SystemConfigVm = systemConfigVm;
        BaseConfigVm = baseConfigVm;
        RecipeConfigVm = recipeConfigVm;
        SecurityVm = securityVm;
        AuditDiagnosticsVm = auditDiagnosticsVm;
        EventBusBatchVm = eventBusBatchVm;
        FormatBootstrapperVm = formatBootstrapperVm;

        StatusBarText = "已初始化 — Autofac DI + ReactiveUI";
    }

    /// <summary>状态栏文本</summary>
    public string StatusBarText
    {
        get => _statusBarText;
        set => this.RaiseAndSetIfChanged(ref _statusBarText, value);
    }

    /// <summary>系统配置 ViewModel</summary>
    public SystemConfigViewModel SystemConfigVm { get; }

    /// <summary>基础配置 ViewModel</summary>
    public BaseConfigViewModel BaseConfigVm { get; }

    /// <summary>配方管理 ViewModel</summary>
    public RecipeConfigViewModel RecipeConfigVm { get; }

    /// <summary>安全与权限 ViewModel</summary>
    public SecurityViewModel SecurityVm { get; }

    /// <summary>审计与诊断 ViewModel</summary>
    public AuditDiagnosticsViewModel AuditDiagnosticsVm { get; }

    /// <summary>事件与批量 ViewModel</summary>
    public EventBusBatchViewModel EventBusBatchVm { get; }

    /// <summary>格式与引导 ViewModel</summary>
    public FormatBootstrapperViewModel FormatBootstrapperVm { get; }
}
