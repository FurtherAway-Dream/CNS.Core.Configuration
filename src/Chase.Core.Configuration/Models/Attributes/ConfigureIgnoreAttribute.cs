namespace Chase.Core.Configuration.Models.Attributes;

/// <summary>序列化时忽略此属性</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ConfigureIgnoreAttribute : Attribute { }

/// <summary>标记 ICompositeConfigure 的子项集合属性</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ConfigureItemsAttribute : Attribute { }
