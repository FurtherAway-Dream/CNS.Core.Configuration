namespace CNS.Core.Configuration.Demo.ViewModels.Items;

/// <summary>
/// 批量修改项的 UI 编辑包装
/// </summary>
public sealed class BatchModItem
{
    /// <summary>目标配置节名称</summary>
    public string SectionName { get; set; } = string.Empty;

    /// <summary>目标配置节 Key</summary>
    public Guid SectionKey { get; set; }

    /// <summary>属性名称</summary>
    public string PropertyName { get; set; } = string.Empty;

    /// <summary>新值（字符串形式）</summary>
    public string NewValue { get; set; } = string.Empty;
}
