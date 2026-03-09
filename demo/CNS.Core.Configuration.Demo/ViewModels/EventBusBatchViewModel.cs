using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Linq;
using System.Windows.Input;
using CNS.Core.Abstractions;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Batch;
using CNS.Core.Configuration.Events;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Models.Events;
using ReactiveUI;

namespace CNS.Core.Configuration.Demo.ViewModels;

/// <summary>
/// Event Bus &amp; Batch 页面 ViewModel
/// </summary>
public class EventBusBatchViewModel : ReactiveObject
{
    private readonly ConfigEventBus _eventBus;
    private readonly ConfigBatchOperations _batchOps;
    private readonly IConfigureContainer _container;

    private IEventSubscription? _configChangedSub;
    private IEventSubscription? _batchChangedSub;
    private IEventSubscription? _recipeSwitchedSub;
    private bool _isSubscribed;
    private string _batchSectionName = "MainCamera";
    private string _batchPropertyName = "ExposureTime";
    private string _batchNewValue = "8000";
    private string _statusText = "就绪";

    /// <summary>初始化 EventBusBatchViewModel。</summary>
    /// <param name="eventBus">配置事件总线。</param>
    /// <param name="batchOps">批量操作服务。</param>
    /// <param name="container">配置容器。</param>
    public EventBusBatchViewModel(
        ConfigEventBus eventBus,
        ConfigBatchOperations batchOps,
        IConfigureContainer container)
    {
        _eventBus = eventBus;
        _batchOps = batchOps;
        _container = container;

        SubscribeCommand = ReactiveCommand.Create(OnSubscribe);
        UnsubscribeCommand = ReactiveCommand.Create(OnUnsubscribe);
        PublishTestEventCommand = ReactiveCommand.Create(OnPublishTestEvent);
        ClearLogCommand = ReactiveCommand.Create(() => EventLog.Clear());
        AddBatchItemCommand = ReactiveCommand.Create(OnAddBatchItem);
        ExecuteBatchCommand = ReactiveCommand.CreateFromTask(OnExecuteBatchAsync);
        ClearBatchCommand = ReactiveCommand.Create(() => BatchItems.Clear());
    }

    /// <summary>是否已订阅</summary>
    public bool IsSubscribed
    {
        get => _isSubscribed;
        set => this.RaiseAndSetIfChanged(ref _isSubscribed, value);
    }

    /// <summary>批量修改目标配置节名称</summary>
    public string BatchSectionName
    {
        get => _batchSectionName;
        set => this.RaiseAndSetIfChanged(ref _batchSectionName, value);
    }

    /// <summary>批量修改属性名</summary>
    public string BatchPropertyName
    {
        get => _batchPropertyName;
        set => this.RaiseAndSetIfChanged(ref _batchPropertyName, value);
    }

    /// <summary>批量修改新值</summary>
    public string BatchNewValue
    {
        get => _batchNewValue;
        set => this.RaiseAndSetIfChanged(ref _batchNewValue, value);
    }

    /// <summary>状态文本</summary>
    public string StatusText
    {
        get => _statusText;
        set => this.RaiseAndSetIfChanged(ref _statusText, value);
    }

    /// <summary>事件日志</summary>
    public ObservableCollection<string> EventLog { get; } = new();

    /// <summary>批量修改项列表</summary>
    public ObservableCollection<string> BatchItems { get; } = new();

    private readonly List<BatchModification> _batchMods = new();

    /// <summary>订阅命令</summary>
    public ReactiveCommand<Unit, Unit> SubscribeCommand { get; }

    /// <summary>取消订阅命令</summary>
    public ReactiveCommand<Unit, Unit> UnsubscribeCommand { get; }

    /// <summary>发布测试事件命令</summary>
    public ReactiveCommand<Unit, Unit> PublishTestEventCommand { get; }

    /// <summary>清除日志命令</summary>
    public ReactiveCommand<Unit, Unit> ClearLogCommand { get; }

    /// <summary>添加批量项命令</summary>
    public ReactiveCommand<Unit, Unit> AddBatchItemCommand { get; }

    /// <summary>执行批量命令</summary>
    public ReactiveCommand<Unit, Unit> ExecuteBatchCommand { get; }

    /// <summary>清除批量项命令</summary>
    public ReactiveCommand<Unit, Unit> ClearBatchCommand { get; }

    private void OnSubscribe()
    {
        if (IsSubscribed) return;

        _configChangedSub = _eventBus.Subscribe<ConfigChangedEvent>(e =>
            AppendLog($"[ConfigChanged] {e.SectionName}.{e.PropertyName}: {e.OldValue} -> {e.NewValue}"));
        _batchChangedSub = _eventBus.Subscribe<BatchChangedEvent>(e =>
            AppendLog($"[BatchChanged] {e.Changes.Count} changes at {e.Timestamp:HH:mm:ss}"));
        _recipeSwitchedSub = _eventBus.Subscribe<RecipeSwitchedEvent>(e =>
            AppendLog($"[RecipeSwitched] {e.PreviousRecipeId} -> {e.CurrentRecipeId}"));

        IsSubscribed = true;
        StatusText = "已订阅事件";
        AppendLog("--- 已订阅 ---");
    }

    private void OnUnsubscribe()
    {
        if (!IsSubscribed) return;

        _configChangedSub?.Dispose();
        _batchChangedSub?.Dispose();
        _recipeSwitchedSub?.Dispose();
        _configChangedSub = null;
        _batchChangedSub = null;
        _recipeSwitchedSub = null;

        IsSubscribed = false;
        StatusText = "已取消订阅";
        AppendLog("--- 已取消订阅 ---");
    }

    private void OnPublishTestEvent()
    {
        var evt = new ConfigChangedEvent(
            Guid.NewGuid(),
            "TestSection",
            "TestProperty",
            "OldValue",
            "NewValue",
            DateTime.UtcNow);
        _eventBus.Publish(evt);
        StatusText = "已发布测试事件";
    }

    private void OnAddBatchItem()
    {
        var section = _container.Sections
            .FirstOrDefault(s => s.Name == BatchSectionName);

        if (section == null)
        {
            StatusText = $"未找到配置节: {BatchSectionName}";
            return;
        }

        var mod = new BatchModification
        {
            SectionKey = section.Key,
            PropertyName = BatchPropertyName,
            NewValue = BatchNewValue,
        };
        _batchMods.Add(mod);
        BatchItems.Add($"{BatchSectionName}.{BatchPropertyName} = {BatchNewValue}");
        StatusText = $"已添加批量项（共 {_batchMods.Count} 项）";
    }

    private async Task OnExecuteBatchAsync()
    {
        if (_batchMods.Count == 0)
        {
            StatusText = "无批量项可执行";
            return;
        }

        try
        {
            var result = await _batchOps.ExecuteAsync(_batchMods);
            if (result.IsSuccess && result.Content != null)
            {
                var br = result.Content;
                StatusText = $"批量完成: {br.SucceededCount} 成功, {br.FailedCount} 失败";
                AppendLog($"[Batch] {br.SucceededCount}/{br.TotalCount} succeeded");
            }
            else
            {
                StatusText = $"批量失败: {result.Message}";
            }

            _batchMods.Clear();
            BatchItems.Clear();
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private void AppendLog(string message)
    {
        EventLog.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {message}");
    }
}
