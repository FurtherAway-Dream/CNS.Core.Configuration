namespace Chase.Core.Configuration.Models.Attributes;

/// <summary>参数范围元数据</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ParameterRangeAttribute : Attribute
{
    public double Min { get; set; } = double.MinValue;
    public double Max { get; set; } = double.MaxValue;
    public double Step { get; set; } = 1.0;
    public string? Unit { get; set; }
    public string? Description { get; set; }
}
