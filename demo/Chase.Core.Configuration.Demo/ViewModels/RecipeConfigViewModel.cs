using Chase.Core.Configuration.Demo.Models;
using Chase.Core.Configuration.Serialization;
using Chase.Core.Mvvm;
using Chase.Core.Mvvm.Command;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows.Input;

namespace Chase.Core.Configuration.Demo.ViewModels;

/// <summary>
/// Recipe 配置页面 ViewModel
/// </summary>
public class RecipeConfigViewModel : ViewModelBindableBase
{
    private readonly InspectionRecipeConfig _recipeConfig = new();
    private readonly ConfigureSerializer _serializer = new();
    private readonly string _recipeDir;
    private string _recipeName = "Recipe_001";
    private string _statusText = "Ready";
    private string? _selectedRecipe;

    public RecipeConfigViewModel()
    {
        _recipeDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Chase", "Demo", "Config", "recipes");
        Directory.CreateDirectory(_recipeDir);

        _serializer.RegisterType(typeof(InspectionRecipeConfig));

        SaveAsCommand = new AsyncRelayCommand(OnSaveAsAsync);
        LoadCommand = new AsyncRelayCommand(OnLoadAsync);
        RestoreDefaultCommand = new RelayCommand(OnRestoreDefault);
        SwitchCommand = new AsyncRelayCommand(OnSwitchAsync);

        RefreshRecipeList();
    }

    public double Threshold
    {
        get => _recipeConfig.Threshold;
        set { _recipeConfig.Threshold = value; RaisePropertyChanged(); }
    }

    public int ExposureTime
    {
        get => _recipeConfig.ExposureTime;
        set { _recipeConfig.ExposureTime = value; RaisePropertyChanged(); }
    }

    public string AlgorithmName
    {
        get => _recipeConfig.AlgorithmName;
        set { _recipeConfig.AlgorithmName = value; RaisePropertyChanged(); }
    }

    public bool EnableAutoFocus
    {
        get => _recipeConfig.EnableAutoFocus;
        set { _recipeConfig.EnableAutoFocus = value; RaisePropertyChanged(); }
    }

    public string RecipeName { get => _recipeName; set => SetProperty(ref _recipeName, value); }
    public string StatusText { get => _statusText; set => SetProperty(ref _statusText, value); }
    public string? SelectedRecipe { get => _selectedRecipe; set => SetProperty(ref _selectedRecipe, value); }
    public ObservableCollection<string> RecipeList { get; } = new();

    public ICommand SaveAsCommand { get; }
    public ICommand LoadCommand { get; }
    public ICommand RestoreDefaultCommand { get; }
    public ICommand SwitchCommand { get; }

    private async Task OnSaveAsAsync()
    {
        try
        {
            var filePath = Path.Combine(_recipeDir, $"{RecipeName}.json");
            var result = await _serializer.SerializeAllAsync(filePath, [_recipeConfig]);
            StatusText = result.IsSuccess ? $"Saved as {RecipeName}" : $"Save failed: {result.Message}";
            RefreshRecipeList();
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
            var filePath = Path.Combine(_recipeDir, $"{RecipeName}.json");
            await LoadFromFileAsync(filePath);
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnSwitchAsync()
    {
        if (string.IsNullOrEmpty(SelectedRecipe)) return;
        try
        {
            var filePath = Path.Combine(_recipeDir, SelectedRecipe);
            await LoadFromFileAsync(filePath);
            RecipeName = Path.GetFileNameWithoutExtension(SelectedRecipe);
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task LoadFromFileAsync(string filePath)
    {
        if (!File.Exists(filePath))
        {
            StatusText = "File not found";
            return;
        }

        var result = await _serializer.DeserializeAllAsync(filePath);
        if (result.IsSuccess && result.Content?.Sections.Count > 0)
        {
            var loaded = result.Content.Sections[0] as InspectionRecipeConfig;
            if (loaded != null)
            {
                Threshold = loaded.Threshold;
                ExposureTime = loaded.ExposureTime;
                AlgorithmName = loaded.AlgorithmName;
                EnableAutoFocus = loaded.EnableAutoFocus;
                StatusText = $"Loaded: {Path.GetFileNameWithoutExtension(filePath)}";
            }
        }
        else
        {
            StatusText = $"Load failed: {result.Message}";
        }
    }

    private void OnRestoreDefault()
    {
        _recipeConfig.RestoreDefault();
        RaisePropertyChanged(nameof(Threshold));
        RaisePropertyChanged(nameof(ExposureTime));
        RaisePropertyChanged(nameof(AlgorithmName));
        RaisePropertyChanged(nameof(EnableAutoFocus));
        StatusText = "Restored to defaults";
    }

    private void RefreshRecipeList()
    {
        RecipeList.Clear();
        if (Directory.Exists(_recipeDir))
        {
            foreach (var file in Directory.GetFiles(_recipeDir, "*.json").OrderBy(f => f))
            {
                RecipeList.Add(Path.GetFileName(file));
            }
        }
    }
}
