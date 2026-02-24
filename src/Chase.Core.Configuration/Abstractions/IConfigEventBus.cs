using Chase.Core.Abstractions;
using Chase.Core.Configuration.Models.Events;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>配置事件总线 — 继承通用 IEventBus，扩展配置专用批处理</summary>
public interface IConfigEventBus : IEventBus
{
    /// <summary>开始变更批处理</summary>
    IConfigChangeBatch BeginBatch();
}

/// <summary>变更批处理句柄</summary>
public interface IConfigChangeBatch : IDisposable
{
    /// <summary>批处理中的变更列表</summary>
    IReadOnlyList<PropertyChangedConfigEvent> Changes { get; }
}
