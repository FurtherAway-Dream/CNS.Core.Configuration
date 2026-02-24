namespace Chase.Core.Configuration.Models.Attributes;

/// <summary>敏感数据标记</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SensitiveAttribute : Attribute
{
    public MaskStyle MaskStyle { get; set; } = MaskStyle.FullMask;
}
