namespace CNS.Core.Configuration.Models.Attributes;

/// <summary>参数范围元数据</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ParameterRangeAttribute : Attribute
{
    /// <summary>最小值，默认 double.MinValue</summary>
    public double Min { get; set; } = double.MinValue;

    /// <summary>最大值，默认 double.MaxValue</summary>
    public double Max { get; set; } = double.MaxValue;

    /// <summary>步进值，默认 1.0</summary>
    public double Step { get; set; } = 1.0;

    /// <summary>参数单位（如 mm、μm、°C）</summary>
    public string? Unit { get; set; }

    /// <summary>参数描述</summary>
    public string? Description { get; set; }
}
