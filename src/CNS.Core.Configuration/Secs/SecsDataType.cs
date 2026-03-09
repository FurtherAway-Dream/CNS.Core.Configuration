namespace CNS.Core.Configuration.Secs;

/// <summary>SECS 参数类型</summary>
public enum SecsParameterKind
{
    /// <summary>设备常量</summary>
    EquipmentConstant,

    /// <summary>状态变量</summary>
    StatusVariable,

    /// <summary>数据变量</summary>
    DataVariable
}

/// <summary>SECS 数据类型</summary>
public enum SecsDataType
{
    /// <summary>ASCII 字符串</summary>
    ASCII,

    /// <summary>布尔值</summary>
    Boolean,

    /// <summary>二进制数据</summary>
    Binary,

    /// <summary>有符号 1 字节整数</summary>
    I1,

    /// <summary>有符号 2 字节整数</summary>
    I2,

    /// <summary>有符号 4 字节整数</summary>
    I4,

    /// <summary>有符号 8 字节整数</summary>
    I8,

    /// <summary>无符号 1 字节整数</summary>
    U1,

    /// <summary>无符号 2 字节整数</summary>
    U2,

    /// <summary>无符号 4 字节整数</summary>
    U4,

    /// <summary>无符号 8 字节整数</summary>
    U8,

    /// <summary>4 字节浮点数</summary>
    F4,

    /// <summary>8 字节浮点数</summary>
    F8,

    /// <summary>列表类型</summary>
    List
}
