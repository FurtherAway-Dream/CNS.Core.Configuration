using Chase.Core.Configuration.System;
using Chase.Core.Mvvm;
using Chase.Core.Mvvm.Command;
using System;
using System.IO;
using System.Windows.Input;

namespace Chase.Core.Configuration.Demo.ViewModels;

/// <summary>
/// System 配置页面 ViewModel
/// </summary>
public class SystemConfigViewModel : ViewModelBindableBase
{
    private readonly JsonFileOperation _fileOp;
    private string _section = "General";
    private string _key = "Language";
    private string _value = string.Empty;
    private string _log = string.Empty;

    public SystemConfigViewModel()
    {
        var configDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Chase", "Demo", "Config", "system");
        Directory.CreateDirectory(configDir);

        var filePath = Path.Combine(configDir, "system.json");
        _fileOp = new JsonFileOperation(filePath);

        ReadCommand = new RelayCommand(OnRead);
        WriteCommand = new RelayCommand(OnWrite);

        AppendLog($"System config path: {filePath}");
    }

    public string Section { get => _section; set => SetProperty(ref _section, value); }
    public string Key { get => _key; set => SetProperty(ref _key, value); }
    public string Value { get => _value; set => SetProperty(ref _value, value); }
    public string Log { get => _log; set => SetProperty(ref _log, value); }

    public ICommand ReadCommand { get; }
    public ICommand WriteCommand { get; }

    private void OnRead()
    {
        try
        {
            var result = _fileOp.GetValue<string>(Section, Key);
            Value = result ?? "(null)";
            AppendLog($"Read [{Section}][{Key}] = {Value}");
        }
        catch (Exception ex)
        {
            AppendLog($"Read error: {ex.Message}");
        }
    }

    private void OnWrite()
    {
        try
        {
            _fileOp.SetValue(Section, Key, Value);
            _ = _fileOp.SaveAsync();
            AppendLog($"Write [{Section}][{Key}] = {Value}");
        }
        catch (Exception ex)
        {
            AppendLog($"Write error: {ex.Message}");
        }
    }

    private void AppendLog(string message)
    {
        Log = $"[{DateTime.Now:HH:mm:ss}] {message}\n{Log}";
    }
}
