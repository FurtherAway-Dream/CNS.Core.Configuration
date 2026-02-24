using Chase.Core.Configuration.Base;
using Chase.Core.Configuration.Models.Attributes;

namespace Chase.Core.Configuration.Demo.Models;

/// <summary>
/// 示例：检测配方配置（Recipe 级别）
/// </summary>
public sealed class InspectionRecipeConfig : RecipeConfigureBase
{
    private double _threshold = 0.5;
    private int _exposureTime = 1000;
    private string _algorithmName = "Default";
    private bool _enableAutoFocus = true;

    [ParameterRange(Min = 0.0, Max = 1.0, Step = 0.01, Unit = "")]
    public double Threshold
    {
        get => _threshold;
        set { if (Math.Abs(_threshold - value) > 0.0001) { _threshold = value; MarkDirty(); } }
    }

    [ParameterRange(Min = 100, Max = 50000, Step = 100, Unit = "us")]
    public int ExposureTime
    {
        get => _exposureTime;
        set { if (_exposureTime != value) { _exposureTime = value; MarkDirty(); } }
    }

    public string AlgorithmName
    {
        get => _algorithmName;
        set { if (_algorithmName != value) { _algorithmName = value ?? "Default"; MarkDirty(); } }
    }

    public bool EnableAutoFocus
    {
        get => _enableAutoFocus;
        set { if (_enableAutoFocus != value) { _enableAutoFocus = value; MarkDirty(); } }
    }

    protected override void OnRestoreDefault(object? param)
    {
        Threshold = 0.5;
        ExposureTime = 1000;
        AlgorithmName = "Default";
        EnableAutoFocus = true;
    }
}
