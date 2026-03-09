namespace CNS.Core.Configuration.Models.Attributes;

/// <summary>敏感数据标记</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SensitiveAttribute : Attribute
{
    /// <summary>脱敏显示样式，默认全遮盖</summary>
    public MaskStyle MaskStyle { get; set; } = MaskStyle.FullMask;
}
