using Chase.Core.Abstractions;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models.Events;
using Chase.Core.Events;

namespace Chase.Core.Configuration.Events;

/// <summary>
/// 配置事件总线 — 组合模式包装 EventBus，扩展批处理能力
/// </summary>
public sealed class ConfigEventBus : IConfigEventBus
{
    private readonly EventBus _inner = new();

    /// <inheritdoc />
    public void Publish<TEvent>(TEvent @event) where TEvent : class
        => _inner.Publish(@event);

    /// <inheritdoc />
    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
        => _inner.PublishAsync(@event, ct);

    /// <inheritdoc />
    public IEventSubscription Subscribe<TEvent>(Action<TEvent> handler,
        EventThreadOption threadOption = EventThreadOption.PublisherThread,
        Func<TEvent, bool>? filter = null) where TEvent : class
        => _inner.Subscribe(handler, threadOption, filter);

    /// <inheritdoc />
    public IEventSubscription Subscribe<TEvent>(Func<TEvent, Task> handler,
        EventThreadOption threadOption = EventThreadOption.BackgroundThread,
        Func<TEvent, bool>? filter = null) where TEvent : class
        => _inner.Subscribe(handler, threadOption, filter);

    /// <summary>订阅事件（仅带过滤器的便捷方法）</summary>
    public IEventSubscription Subscribe<TEvent>(Action<TEvent> handler,
        Func<TEvent, bool>? filter) where TEvent : class
        => _inner.Subscribe(handler, EventThreadOption.PublisherThread, filter);

    /// <inheritdoc />
    public void ClearSubscriptions<TEvent>() where TEvent : class
        => _inner.ClearSubscriptions<TEvent>();

    /// <inheritdoc />
    public void ClearAllSubscriptions()
        => _inner.ClearAllSubscriptions();

    /// <inheritdoc />
    public IConfigChangeBatch BeginBatch()
    {
        return new ConfigChangeBatch(this);
    }

    /// <inheritdoc />
    public void Dispose() => _inner.Dispose();

    private sealed class ConfigChangeBatch : IConfigChangeBatch
    {
        private readonly ConfigEventBus _bus;
        private readonly List<PropertyChangedConfigEvent> _changes = new();
        private bool _disposed;

        public ConfigChangeBatch(ConfigEventBus bus)
        {
            _bus = bus;
        }

        public IReadOnlyList<PropertyChangedConfigEvent> Changes => _changes;

        /// <summary>记录变更</summary>
        public void RecordChange(PropertyChangedConfigEvent change)
        {
            _changes.Add(change);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            if (_changes.Count > 0)
            {
                _bus.Publish(new BatchChangedEvent(_changes.ToList(), DateTime.UtcNow));
            }
        }
    }
}
