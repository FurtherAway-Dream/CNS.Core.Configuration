using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models.Attributes;

namespace CNS.Core.Configuration.Demo.Models.Recipe;

/// <summary>
/// 缺陷分类配置（Recipe 级别）
/// </summary>
public sealed class DefectClassificationConfig : RecipeConfigureBase
{
    private string _modelPath = "models/defect_v1.onnx";
    private string _modelVersion = "1.0.0";
    private double _confidenceThreshold = 0.8;
    private int _maxClassCount = 10;
    private bool _enableAutoClassify = true;
    private string _fallbackClass = "Unknown";

    /// <summary>模型文件路径</summary>
    public string ModelPath
    {
        get => _modelPath;
        set => SetConfigProperty(ref _modelPath, value ?? "models/defect_v1.onnx");
    }

    /// <summary>模型版本</summary>
    public string ModelVersion
    {
        get => _modelVersion;
        set => SetConfigProperty(ref _modelVersion, value ?? "1.0.0");
    }

    /// <summary>置信度阈值</summary>
    [ParameterRange(Min = 0.0, Max = 1.0, Step = 0.01)]
    public double ConfidenceThreshold
    {
        get => _confidenceThreshold;
        set => SetConfigProperty(ref _confidenceThreshold, value, 0.0001);
    }

    /// <summary>最大分类数</summary>
    [ParameterRange(Min = 2, Max = 100, Step = 1)]
    public int MaxClassCount
    {
        get => _maxClassCount;
        set => SetConfigProperty(ref _maxClassCount, value);
    }

    /// <summary>是否启用自动分类</summary>
    public bool EnableAutoClassify
    {
        get => _enableAutoClassify;
        set => SetConfigProperty(ref _enableAutoClassify, value);
    }

    /// <summary>兜底分类名称</summary>
    public string FallbackClass
    {
        get => _fallbackClass;
        set => SetConfigProperty(ref _fallbackClass, value ?? "Unknown");
    }

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        ModelPath = "models/defect_v1.onnx";
        ModelVersion = "1.0.0";
        ConfidenceThreshold = 0.8;
        MaxClassCount = 10;
        EnableAutoClassify = true;
        FallbackClass = "Unknown";
    }
}
