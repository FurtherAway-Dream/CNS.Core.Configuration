using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Demo.Models.Enums;
using CNS.Core.Configuration.Models.Attributes;

namespace CNS.Core.Configuration.Demo.Models.Recipe;

/// <summary>
/// 检测算法配置（Recipe 级别）
/// </summary>
public sealed class InspectionAlgorithmConfig : RecipeConfigureBase
{
    private double _threshold = 0.5;
    private double _minDefectSize = 1.0;
    private double _maxDefectSize = 1000.0;
    private SearchMode _searchMode = SearchMode.Raster;
    private int _searchStepX = 100;
    private int _searchStepY = 100;
    private string _algorithmName = "PatternMatch";
    private double _matchScore = 0.85;

    /// <summary>缺陷判定阈值</summary>
    [ParameterRange(Min = 0.0, Max = 1.0, Step = 0.01)]
    public double Threshold
    {
        get => _threshold;
        set => SetConfigProperty(ref _threshold, value, 0.0001);
    }

    /// <summary>最小缺陷尺寸，单位 um</summary>
    [ParameterRange(Min = 0.1, Max = 100.0, Step = 0.1, Unit = "um")]
    public double MinDefectSize
    {
        get => _minDefectSize;
        set => SetConfigProperty(ref _minDefectSize, value, 0.001);
    }

    /// <summary>最大缺陷尺寸，单位 um</summary>
    [ParameterRange(Min = 10.0, Max = 10000.0, Step = 1.0, Unit = "um")]
    public double MaxDefectSize
    {
        get => _maxDefectSize;
        set => SetConfigProperty(ref _maxDefectSize, value, 0.001);
    }

    /// <summary>搜索模式</summary>
    public SearchMode SearchMode
    {
        get => _searchMode;
        set => SetConfigProperty(ref _searchMode, value);
    }

    /// <summary>搜索步长 X，单位 px</summary>
    [ParameterRange(Min = 1, Max = 1000, Step = 1, Unit = "px")]
    public int SearchStepX
    {
        get => _searchStepX;
        set => SetConfigProperty(ref _searchStepX, value);
    }

    /// <summary>搜索步长 Y，单位 px</summary>
    [ParameterRange(Min = 1, Max = 1000, Step = 1, Unit = "px")]
    public int SearchStepY
    {
        get => _searchStepY;
        set => SetConfigProperty(ref _searchStepY, value);
    }

    /// <summary>算法名称</summary>
    public string AlgorithmName
    {
        get => _algorithmName;
        set => SetConfigProperty(ref _algorithmName, value ?? "PatternMatch");
    }

    /// <summary>匹配分数阈值</summary>
    [ParameterRange(Min = 0.0, Max = 1.0, Step = 0.01)]
    public double MatchScore
    {
        get => _matchScore;
        set => SetConfigProperty(ref _matchScore, value, 0.0001);
    }

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        Threshold = 0.5;
        MinDefectSize = 1.0;
        MaxDefectSize = 1000.0;
        SearchMode = SearchMode.Raster;
        SearchStepX = 100;
        SearchStepY = 100;
        AlgorithmName = "PatternMatch";
        MatchScore = 0.85;
    }
}
