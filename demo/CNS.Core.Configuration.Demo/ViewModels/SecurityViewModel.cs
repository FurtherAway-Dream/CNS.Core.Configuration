using System.Reactive;
using System.Reactive.Linq;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Security;
using ReactiveUI;

namespace CNS.Core.Configuration.Demo.ViewModels;

/// <summary>
/// Security &amp; Access 页面 ViewModel
/// </summary>
public class SecurityViewModel : ReactiveObject
{
    private readonly ConfigAccessControl _accessControl;
    private readonly ConfigLockService _lockService;
    private readonly ConfigEncryptionService _encryption;
    private readonly Dictionary<ConfigurationTier, IDisposable> _lockHandles = new();

    private string _operatorId = "engineer";
    private string _selectedRole = "Engineer";
    private string _accessResult = string.Empty;
    private string _lockStatus = string.Empty;
    private string _encryptInput = "SensitiveData123";
    private string _encryptOutput = string.Empty;
    private string _maskOutput = string.Empty;
    private string _statusText = "就绪";

    /// <summary>初始化 SecurityViewModel。</summary>
    /// <param name="accessControl">访问控制服务</param>
    /// <param name="lockService">锁定服务</param>
    /// <param name="encryption">加密服务</param>
    public SecurityViewModel(
        ConfigAccessControl accessControl,
        ConfigLockService lockService,
        ConfigEncryptionService encryption)
    {
        _accessControl = accessControl;
        _lockService = lockService;
        _encryption = encryption;

        CheckAccessCommand = ReactiveCommand.Create(OnCheckAccess);
        SetRoleCommand = ReactiveCommand.Create(OnSetRole);
        LockTierCommand = ReactiveCommand.Create<string>(OnLockTier);
        UnlockTierCommand = ReactiveCommand.Create<string>(OnUnlockTier);
        RefreshLockStatusCommand = ReactiveCommand.Create(OnRefreshLockStatus);
        EncryptCommand = ReactiveCommand.Create(OnEncrypt);
        DecryptCommand = ReactiveCommand.Create(OnDecrypt);
        MaskFullCommand = ReactiveCommand.Create(() => OnMask(MaskStyle.FullMask));
        MaskPartialCommand = ReactiveCommand.Create(() => OnMask(MaskStyle.PartialMask));
        MaskHashCommand = ReactiveCommand.Create(() => OnMask(MaskStyle.HashDisplay));

        OnRefreshLockStatus();
    }

    /// <summary>操作员 ID</summary>
    public string OperatorId { get => _operatorId; set => this.RaiseAndSetIfChanged(ref _operatorId, value); }

    /// <summary>选中的角色</summary>
    public string SelectedRole { get => _selectedRole; set => this.RaiseAndSetIfChanged(ref _selectedRole, value); }

    /// <summary>访问检查结果</summary>
    public string AccessResult { get => _accessResult; set => this.RaiseAndSetIfChanged(ref _accessResult, value); }

    /// <summary>锁定状态</summary>
    public string LockStatus { get => _lockStatus; set => this.RaiseAndSetIfChanged(ref _lockStatus, value); }

    /// <summary>加密输入</summary>
    public string EncryptInput { get => _encryptInput; set => this.RaiseAndSetIfChanged(ref _encryptInput, value); }

    /// <summary>加密输出</summary>
    public string EncryptOutput { get => _encryptOutput; set => this.RaiseAndSetIfChanged(ref _encryptOutput, value); }

    /// <summary>脱敏输出</summary>
    public string MaskOutput { get => _maskOutput; set => this.RaiseAndSetIfChanged(ref _maskOutput, value); }

    /// <summary>状态文本</summary>
    public string StatusText { get => _statusText; set => this.RaiseAndSetIfChanged(ref _statusText, value); }

    /// <summary>可用角色列表</summary>
    public string[] AvailableRoles { get; } = ["Operator", "Engineer", "Admin"];

    /// <summary>检查访问权限命令</summary>
    public ReactiveCommand<Unit, Unit> CheckAccessCommand { get; }

    /// <summary>设置角色命令</summary>
    public ReactiveCommand<Unit, Unit> SetRoleCommand { get; }

    /// <summary>锁定层级命令</summary>
    public ReactiveCommand<string, Unit> LockTierCommand { get; }

    /// <summary>解锁层级命令</summary>
    public ReactiveCommand<string, Unit> UnlockTierCommand { get; }

    /// <summary>刷新锁定状态命令</summary>
    public ReactiveCommand<Unit, Unit> RefreshLockStatusCommand { get; }

    /// <summary>加密命令</summary>
    public ReactiveCommand<Unit, Unit> EncryptCommand { get; }

    /// <summary>解密命令</summary>
    public ReactiveCommand<Unit, Unit> DecryptCommand { get; }

    /// <summary>完全脱敏命令</summary>
    public ReactiveCommand<Unit, Unit> MaskFullCommand { get; }

    /// <summary>部分脱敏命令</summary>
    public ReactiveCommand<Unit, Unit> MaskPartialCommand { get; }

    /// <summary>哈希脱敏命令</summary>
    public ReactiveCommand<Unit, Unit> MaskHashCommand { get; }

    private void OnSetRole()
    {
        _accessControl.SetUserRole(OperatorId, SelectedRole);
        StatusText = $"已设置 {OperatorId} -> {SelectedRole}";
    }

    private void OnCheckAccess()
    {
        var lines = new List<string>
        {
            $"User: {OperatorId}",
            $"  System — Read: {_accessControl.CanRead(OperatorId, ConfigurationTier.System)}, Modify: {_accessControl.CanModify(OperatorId, ConfigurationTier.System)}",
            $"  Base   — Read: {_accessControl.CanRead(OperatorId, ConfigurationTier.Base)}, Modify: {_accessControl.CanModify(OperatorId, ConfigurationTier.Base)}",
            $"  Recipe — Read: {_accessControl.CanRead(OperatorId, ConfigurationTier.Recipe)}, Modify: {_accessControl.CanModify(OperatorId, ConfigurationTier.Recipe)}",
        };
        AccessResult = string.Join("\n", lines);
    }

    private void OnLockTier(string tierName)
    {
        if (!Enum.TryParse<ConfigurationTier>(tierName, out var tier)) return;
        try
        {
            if (_lockHandles.ContainsKey(tier))
            {
                StatusText = $"{tier} 已被锁定";
                return;
            }
            var handle = _lockService.Lock(tier, $"Demo lock by {OperatorId}");
            _lockHandles[tier] = handle;
            StatusText = $"已锁定: {tier}";
            OnRefreshLockStatus();
        }
        catch (Exception ex)
        {
            StatusText = $"锁定失败: {ex.Message}";
        }
    }

    private void OnUnlockTier(string tierName)
    {
        if (!Enum.TryParse<ConfigurationTier>(tierName, out var tier)) return;
        if (_lockHandles.TryGetValue(tier, out var handle))
        {
            handle.Dispose();
            _lockHandles.Remove(tier);
            StatusText = $"已解锁: {tier}";
            OnRefreshLockStatus();
        }
        else
        {
            StatusText = $"{tier} 未被当前会话锁定";
        }
    }

    private void OnRefreshLockStatus()
    {
        var lines = new List<string>
        {
            $"System: {(_lockService.IsLocked(ConfigurationTier.System) ? "已锁定" : "未锁定")}",
            $"Base:   {(_lockService.IsLocked(ConfigurationTier.Base) ? "已锁定" : "未锁定")}",
            $"Recipe: {(_lockService.IsLocked(ConfigurationTier.Recipe) ? "已锁定" : "未锁定")}",
        };
        LockStatus = string.Join("\n", lines);
    }

    private void OnEncrypt()
    {
        try
        {
            EncryptOutput = _encryption.Encrypt(EncryptInput);
            StatusText = "已加密";
        }
        catch (Exception ex)
        {
            StatusText = $"加密错误: {ex.Message}";
        }
    }

    private void OnDecrypt()
    {
        try
        {
            if (string.IsNullOrEmpty(EncryptOutput))
            {
                StatusText = "无内容可解密";
                return;
            }
            EncryptInput = _encryption.Decrypt(EncryptOutput);
            StatusText = "已解密";
        }
        catch (Exception ex)
        {
            StatusText = $"解密错误: {ex.Message}";
        }
    }

    private void OnMask(MaskStyle style)
    {
        MaskOutput = _encryption.Mask(EncryptInput, style);
        StatusText = $"已脱敏 ({style})";
    }
}
