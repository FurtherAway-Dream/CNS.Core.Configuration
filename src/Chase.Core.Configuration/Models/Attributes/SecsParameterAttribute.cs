using Chase.Core.Configuration.Secs;

namespace Chase.Core.Configuration.Models.Attributes;

/// <summary>SECS 参数元数据标注</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SecsParameterAttribute : Attribute
{
    /// <summary>ECID 或 SVID</summary>
    public long Id { get; }

    /// <summary>参数类型</summary>
    public SecsParameterKind Kind { get; }

    /// <summary>数据类型</summary>
    public SecsDataType DataType { get; }

    /// <summary>单位</summary>
    public string? Unit { get; set; }

    public SecsParameterAttribute(long id, SecsParameterKind kind, SecsDataType dataType)
    {
        Id = id;
        Kind = kind;
        DataType = dataType;
    }
}
