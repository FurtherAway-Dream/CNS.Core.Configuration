namespace Chase.Core.Configuration.Secs;

/// <summary>SECS 参数类型</summary>
public enum SecsParameterKind
{
    EquipmentConstant,
    StatusVariable,
    DataVariable
}

/// <summary>SECS 数据类型</summary>
public enum SecsDataType
{
    ASCII, Boolean, Binary,
    I1, I2, I4, I8,
    U1, U2, U4, U8,
    F4, F8,
    List
}
