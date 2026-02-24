using System.Reflection;
using Chase.Core.Configuration.Secs;

namespace Chase.Core.Configuration.Secs.Models;

/// <summary>SECS 参数条目</summary>
public sealed class SecsParameterEntry
{
    /// <summary>参数 ID (ECID/SVID)</summary>
    public long Id { get; set; }

    /// <summary>参数类型</summary>
    public SecsParameterKind Kind { get; set; }

    /// <summary>数据类型</summary>
    public SecsDataType DataType { get; set; }

    /// <summary>属性名</summary>
    public string PropertyName { get; set; } = "";

    /// <summary>配置节名称</summary>
    public string SectionName { get; set; } = "";

    /// <summary>配置节 Key</summary>
    public Guid SectionKey { get; set; }

    /// <summary>单位</summary>
    public string? Unit { get; set; }

    /// <summary>当前值</summary>
    public object? CurrentValue { get; set; }

    /// <summary>属性反射信息（运行时使用）</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public PropertyInfo? Property { get; set; }

    /// <summary>所属配置节实例（运行时使用）</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public object? Section { get; set; }
}

/// <summary>SECS 参数设置结果</summary>
public sealed class SecsSetResult
{
    /// <summary>参数 ID</summary>
    public long Id { get; set; }

    /// <summary>是否成功</summary>
    public bool Success { get; set; }

    /// <summary>错误消息</summary>
    public string? Message { get; set; }
}

/// <summary>SECS 参数值</summary>
public sealed class SecsParameterValue
{
    /// <summary>参数 ID</summary>
    public long Id { get; set; }

    /// <summary>值</summary>
    public object? Value { get; set; }
}

/// <summary>配方传输结果</summary>
public sealed class RecipeTransferResult
{
    /// <summary>是否成功</summary>
    public bool Success { get; set; }

    /// <summary>配方 ID</summary>
    public string? RecipeId { get; set; }

    /// <summary>传输字节数</summary>
    public long BytesTransferred { get; set; }
}
