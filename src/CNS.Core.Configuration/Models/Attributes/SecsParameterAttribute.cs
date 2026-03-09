using CNS.Core.Configuration.Secs;

namespace CNS.Core.Configuration.Models.Attributes;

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

    /// <summary>初始化 SecsParameterAttribute</summary>
    /// <param name="id">ECID 或 SVID 编号</param>
    /// <param name="kind">参数类型（EC/SV）</param>
    /// <param name="dataType">SECS 数据类型</param>
    public SecsParameterAttribute(long id, SecsParameterKind kind, SecsDataType dataType)
    {
        Id = id;
        Kind = kind;
        DataType = dataType;
    }
}
