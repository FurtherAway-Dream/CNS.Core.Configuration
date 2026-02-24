using Chase.Core.Configuration.Demo.Models;
using Chase.Core.Configuration.Serialization;
using Chase.Core.Mvvm;
using Chase.Core.Mvvm.Command;
using System;
using System.IO;
using System.Text.Json;
using System.Windows.Input;

namespace Chase.Core.Configuration.Demo.ViewModels;

/// <summary>
/// Base 配置页面 ViewModel
/// </summary>
public class BaseConfigViewModel : ViewModelBindableBase
{
    private readonly AxisConfig _axisConfig = new();
    private readonly ConfigureSerializer _serializer = new();
    private readonly string _configDir;
    private string _statusText = "Ready";
    private string _jsonPreview = string.Empty;

    public BaseConfigViewModel()
    {
        _configDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Chase", "Demo", "Config", "base");
        Directory.CreateDirectory(_configDir);

        _serializer.RegisterType(typeof(AxisConfig));

        SaveCommand = new AsyncRelayCommand(OnSaveAsync);
        LoadCommand = new AsyncRelayCommand(OnLoadAsync);
        RestoreDefaultCommand = new RelayCommand(OnRestoreDefault);

        UpdateJsonPreview();
    }

    public double Speed
    {
        get => _axisConfig.Speed;
        set { _axisConfig.Speed = value; RaisePropertyChanged(); UpdateJsonPreview(); }
    }

    public double Acceleration
    {
        get => _axisConfig.Acceleration;
        set { _axisConfig.Acceleration = value; RaisePropertyChanged(); UpdateJsonPreview(); }
    }

    public double SoftLimitMin
    {
        get => _axisConfig.SoftLimitMin;
        set { _axisConfig.SoftLimitMin = value; RaisePropertyChanged(); UpdateJsonPreview(); }
    }

    public double SoftLimitMax
    {
        get => _axisConfig.SoftLimitMax;
        set { _axisConfig.SoftLimitMax = value; RaisePropertyChanged(); UpdateJsonPreview(); }
    }

    public string StatusText { get => _statusText; set => SetProperty(ref _statusText, value); }
    public string JsonPreview { get => _jsonPreview; set => SetProperty(ref _jsonPreview, value); }

    public ICommand SaveCommand { get; }
    public ICommand LoadCommand { get; }
    public ICommand RestoreDefaultCommand { get; }

    private async Task OnSaveAsync()
    {
        try
        {
            var filePath = Path.Combine(_configDir, "base.json");
            var result = await _serializer.SerializeAllAsync(filePath, [_axisConfig]);
            StatusText = result.IsSuccess ? "Saved successfully" : $"Save failed: {result.Message}";
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnLoadAsync()
    {
        try
        {
            var filePath = Path.Combine(_configDir, "base.json");
            if (!File.Exists(filePath))
            {
                StatusText = "No saved config found";
                return;
            }

            var result = await _serializer.DeserializeAllAsync(filePath);
            if (result.IsSuccess && result.Content?.Sections.Count > 0)
            {
                var loaded = result.Content.Sections[0] as AxisConfig;
                if (loaded != null)
                {
                    Speed = loaded.Speed;
                    Acceleration = loaded.Acceleration;
                    SoftLimitMin = loaded.SoftLimitMin;
                    SoftLimitMax = loaded.SoftLimitMax;
                    StatusText = "Loaded successfully";
                }
            }
            else
            {
                StatusText = $"Load failed: {result.Message}";
            }
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private void OnRestoreDefault()
    {
        _axisConfig.RestoreDefault();
        RaisePropertyChanged(nameof(Speed));
        RaisePropertyChanged(nameof(Acceleration));
        RaisePropertyChanged(nameof(SoftLimitMin));
        RaisePropertyChanged(nameof(SoftLimitMax));
        UpdateJsonPreview();
        StatusText = "Restored to defaults";
    }

    private void UpdateJsonPreview()
    {
        try
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            JsonPreview = JsonSerializer.Serialize(_axisConfig, options);
        }
        catch
        {
            JsonPreview = "(serialization error)";
        }
    }
}
