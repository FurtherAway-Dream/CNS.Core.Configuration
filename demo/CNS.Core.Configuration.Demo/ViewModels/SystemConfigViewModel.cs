using System.Reactive;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.SystemConfig;
using ReactiveUI;

namespace CNS.Core.Configuration.Demo.ViewModels;

/// <summary>
/// System 配置页面 ViewModel
/// </summary>
public class SystemConfigViewModel : ReactiveObject
{
    private readonly JsonFileOperation _systemFileOp;
    private readonly ConfigurationPathOptions _pathOptions;

    private string _section = "General";
    private string _key = "Language";
    private string _value = string.Empty;
    private string _log = string.Empty;

    /// <summary>初始化 SystemConfigViewModel。</summary>
    public SystemConfigViewModel(JsonFileOperation systemFileOp, ConfigurationPathOptions pathOptions)
    {
        _systemFileOp = systemFileOp;
        _pathOptions = pathOptions;

        ReadCommand = ReactiveCommand.Create(OnRead);
        WriteCommand = ReactiveCommand.Create(OnWrite);
        LoadPresetCommand = ReactiveCommand.Create<string>(OnLoadPreset);

        AppendLog($"系统配置路径: {pathOptions.SystemPath}");
    }

    /// <summary>配置节名称。</summary>
    public string Section { get => _section; set => this.RaiseAndSetIfChanged(ref _section, value); }

    /// <summary>配置键名。</summary>
    public string Key { get => _key; set => this.RaiseAndSetIfChanged(ref _key, value); }

    /// <summary>配置值。</summary>
    public string Value { get => _value; set => this.RaiseAndSetIfChanged(ref _value, value); }

    /// <summary>操作日志文本。</summary>
    public string Log { get => _log; set => this.RaiseAndSetIfChanged(ref _log, value); }

    /// <summary>读取配置命令。</summary>
    public ReactiveCommand<Unit, Unit> ReadCommand { get; }

    /// <summary>写入配置命令。</summary>
    public ReactiveCommand<Unit, Unit> WriteCommand { get; }

    /// <summary>加载预设命令。</summary>
    public ReactiveCommand<string, Unit> LoadPresetCommand { get; }

    private void OnRead()
    {
        try
        {
            var result = _systemFileOp.GetValue<string>(Section, Key);
            Value = result ?? "(null)";
            AppendLog($"读取 [{Section}][{Key}] = {Value}");
        }
        catch (Exception ex)
        {
            AppendLog($"读取错误: {ex.Message}");
        }
    }

    private void OnWrite()
    {
        try
        {
            _systemFileOp.SetValue(Section, Key, Value);
            _ = _systemFileOp.SaveAsync();
            AppendLog($"写入 [{Section}][{Key}] = {Value}");
        }
        catch (Exception ex)
        {
            AppendLog($"写入错误: {ex.Message}");
        }
    }

    private void OnLoadPreset(string? preset)
    {
        switch (preset)
        {
            case "General":
                _systemFileOp.SetValue("General", "Language", "zh-CN");
                _systemFileOp.SetValue("General", "Theme", "Dark");
                _systemFileOp.SetValue("General", "AutoSave", "true");
                break;
            case "Network":
                _systemFileOp.SetValue("Network", "HostIP", "192.168.1.1");
                _systemFileOp.SetValue("Network", "Port", "5000");
                _systemFileOp.SetValue("Network", "Timeout", "30");
                break;
            case "Display":
                _systemFileOp.SetValue("Display", "Resolution", "1920x1080");
                _systemFileOp.SetValue("Display", "RefreshRate", "60");
                _systemFileOp.SetValue("Display", "Fullscreen", "false");
                break;
        }
        _ = _systemFileOp.SaveAsync();
        AppendLog($"已加载预设: {preset}");
    }

    private void AppendLog(string message)
    {
        Log = $"[{DateTime.Now:HH:mm:ss}] {message}\n{Log}";
    }
}
