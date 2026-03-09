using Avalonia.Threading;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Backup;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.ChangeDetection;
using CNS.Core.Configuration.Demo.ViewModels.Items;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Serialization;
using CNS.Core.Configuration.Validation;
using ReactiveUI;
using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Linq;
using System.Windows.Input;

namespace CNS.Core.Configuration.Demo.ViewModels;

/// <summary>
/// Base 配置页面 ViewModel — 多设备 + Undo/Redo + Snapshot + Validation
/// </summary>
public class BaseConfigViewModel : ReactiveObject
{
    private readonly ConfigureSerializer _serializer;
    private readonly DualPathBackupService _backupService;
    private readonly ConfigSnapshotService _snapshotService;
    private readonly ConfigUndoRedoService _undoRedo;
    private readonly ValidationPipeline _validation;
    private readonly IBaseConfiguration _baseConfiguration;
    private readonly ConfigurationPathOptions _pathOptions;

    private string _statusText = "就绪";
    private string _jsonPreview = string.Empty;
    private int _selectedDeviceTab;
    private IConfigure? _selectedSection;
    private object? _selectedObject;
    private bool _canUndo;
    private bool _canRedo;
    private bool _isUndoRedoing;

    /// <summary>初始化 BaseConfigViewModel。</summary>
    public BaseConfigViewModel(
        ConfigureSerializer serializer,
        DualPathBackupService backupService,
        ConfigSnapshotService snapshotService,
        ConfigUndoRedoService undoRedo,
        ValidationPipeline validation,
        IBaseConfiguration baseConfiguration,
        ConfigurationPathOptions pathOptions)
    {
        _serializer = serializer;
        _backupService = backupService;
        _snapshotService = snapshotService;
        _undoRedo = undoRedo;
        _validation = validation;
        _baseConfiguration = baseConfiguration;
        _pathOptions = pathOptions;

        var canUndoObs = this.WhenAnyValue(x => x.CanUndo);
        var canRedoObs = this.WhenAnyValue(x => x.CanRedo);

        SaveCommand = ReactiveCommand.CreateFromTask(OnSaveAsync);
        LoadCommand = ReactiveCommand.CreateFromTask(OnLoadAsync);
        RestoreDefaultCommand = ReactiveCommand.Create(OnRestoreDefault);
        UndoCommand = ReactiveCommand.Create(OnUndo, canUndoObs);
        RedoCommand = ReactiveCommand.Create(OnRedo, canRedoObs);
        CaptureSnapshotCommand = ReactiveCommand.Create(OnCaptureSnapshot);
        CompareSnapshotsCommand = ReactiveCommand.Create(OnCompareSnapshots);
        ValidateCommand = ReactiveCommand.Create(OnValidate);

        RefreshSnapshotList();
        SubscribeAllSections();
        RebuildBaseTree();
    }

    // ── Undo/Redo ──

    /// <summary>是否可撤销</summary>
    public bool CanUndo
    {
        get => _canUndo;
        private set => this.RaiseAndSetIfChanged(ref _canUndo, value);
    }

    /// <summary>是否可重做</summary>
    public bool CanRedo
    {
        get => _canRedo;
        private set => this.RaiseAndSetIfChanged(ref _canRedo, value);
    }

    /// <summary>撤销栈深度</summary>
    public int UndoStackDepth => _undoRedo.UndoStackDepth;

    // ── Snapshot ──

    /// <summary>快照列表</summary>
    public ObservableCollection<SnapshotItem> SnapshotList { get; } = new();

    /// <summary>差异结果</summary>
    public ObservableCollection<DiffItem> DiffResults { get; } = new();

    /// <summary>差异条数（调试用，绑定到 UI 文本）</summary>
    public int DiffCount => DiffResults.Count;

    // ── Validation ──

    /// <summary>验证结果</summary>
    public ObservableCollection<ValidationItem> ValidationResults { get; } = new();

    /// <summary>是否有验证错误</summary>
    public bool HasErrors => ValidationResults.Count > 0;

    // ── Common ──

    /// <summary>选中的设备子 Tab 索引</summary>
    public int SelectedDeviceTab
    {
        get => _selectedDeviceTab;
        set => this.RaiseAndSetIfChanged(ref _selectedDeviceTab, value);
    }

    /// <summary>操作状态文本。</summary>
    public string StatusText
    {
        get => _statusText;
        set => this.RaiseAndSetIfChanged(ref _statusText, value);
    }

    /// <summary>JSON 预览。</summary>
    public string JsonPreview
    {
        get => _jsonPreview;
        set => this.RaiseAndSetIfChanged(ref _jsonPreview, value);
    }

    /// <summary>保存命令</summary>
    public ReactiveCommand<Unit, Unit> SaveCommand { get; }

    /// <summary>加载命令</summary>
    public ReactiveCommand<Unit, Unit> LoadCommand { get; }

    /// <summary>恢复默认值命令</summary>
    public ReactiveCommand<Unit, Unit> RestoreDefaultCommand { get; }

    /// <summary>撤销命令</summary>
    public ReactiveCommand<Unit, Unit> UndoCommand { get; }

    /// <summary>重做命令</summary>
    public ReactiveCommand<Unit, Unit> RedoCommand { get; }

    /// <summary>捕获快照命令</summary>
    public ReactiveCommand<Unit, Unit> CaptureSnapshotCommand { get; }

    /// <summary>对比快照命令</summary>
    public ReactiveCommand<Unit, Unit> CompareSnapshotsCommand { get; }

    /// <summary>验证命令</summary>
    public ReactiveCommand<Unit, Unit> ValidateCommand { get; }

    /// <summary>基础配置对象树。</summary>
    public IReadOnlyList<IConfigure> BaseSections => _baseConfiguration.Sections;

    /// <summary>当前选中树节点。</summary>
    public IConfigure? SelectedSection
    {
        get => _selectedSection;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedSection, value);
            SelectedObject = value;
        }
    }

    /// <summary>当前选中对象。</summary>
    public object? SelectedObject
    {
        get => _selectedObject;
        private set
        {
            this.RaiseAndSetIfChanged(ref _selectedObject, value);
            this.RaisePropertyChanged(nameof(SelectedObjectTypeName));
        }
    }

    /// <summary>当前选中对象类型名。</summary>
    public string SelectedObjectTypeName => SelectedObject?.GetType().Name ?? "(未选择)";

    private async Task OnSaveAsync()
    {
        try
        {
            var diffs = _snapshotService.CompareWithLastSaved();
            if (diffs.Count == 0)
            {
                StatusText = "配置无变更";
                return;
            }

            var filePath = Path.Combine(_pathOptions.BasePath, "base.json");
            var sections = _baseConfiguration.Sections;
            var result = await _serializer.SerializeAllAsync(filePath, sections);
            if (result.IsSuccess)
            {
                await _backupService.BackupAsync(filePath);
                _snapshotService.MarkSaved();
                StatusText = "已保存并备份";
            }
            else
            {
                StatusText = $"保存失败: {result.Message}";
            }
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnLoadAsync()
    {
        try
        {
            var result = await _baseConfiguration.LoadAsync();
            if (result.IsSuccess)
            {
                RebuildBaseTree();
                StatusText = "已加载";
            }
            else
            {
                StatusText = $"加载失败: {result.Message}";
            }
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private void OnRestoreDefault()
    {
        _isUndoRedoing = true;
        try
        {
            if (SelectedSection != null)
            {
                SelectedSection.RestoreDefault();
                StatusText = $"已恢复默认值: {SelectedSection.Name}";
            }
            else
            {
                foreach (var section in _baseConfiguration.Sections)
                    section.RestoreDefault();
                StatusText = "已恢复全部默认值";
            }
        }
        finally
        {
            _isUndoRedoing = false;
        }

        _undoRedo.ClearHistory();
        SyncUndoRedoState();
    }

    private void OnUndo()
    {
        _isUndoRedoing = true;
        try
        {
            _undoRedo.Undo();
        }
        finally
        {
            _isUndoRedoing = false;
        }
        SyncUndoRedoState();
        StatusText = $"撤销 (栈深度: {UndoStackDepth})";
    }

    private void OnRedo()
    {
        _isUndoRedoing = true;
        try
        {
            _undoRedo.Redo();
        }
        finally
        {
            _isUndoRedoing = false;
        }
        SyncUndoRedoState();
        StatusText = $"重做 (栈深度: {UndoStackDepth})";
    }

    private void OnCaptureSnapshot()
    {
        var label = $"Snapshot_{DateTime.Now:HHmmss}";
        _snapshotService.CaptureSnapshot(label);
        RefreshSnapshotList();
        StatusText = $"已捕获: {label}";
    }

    private void OnCompareSnapshots()
    {
        var snapshots = _snapshotService.Snapshots;
        if (snapshots.Count < 2)
        {
            StatusText = "至少需要 2 个快照才能对比";
            return;
        }

        var a = snapshots[^2];
        var b = snapshots[^1];
        var diffs = _snapshotService.Compare(a, b);

        // 确保在 UI 线程更新集合，避免 Avalonia DataGrid 渲染不刷新
        Dispatcher.UIThread.Post(() =>
        {
            RefreshSnapshotList();
            DiffResults.Clear();
            foreach (var diff in diffs)
                DiffResults.Add(DiffItem.FromDifference(diff));
            this.RaisePropertyChanged(nameof(DiffCount));
        });

        StatusText = $"已对比: {a.Label} vs {b.Label} — {diffs.Count} 处差异";
    }

    private void OnValidate()
    {
        ValidationResults.Clear();
        var sections = _baseConfiguration.Sections;
        var results = _validation.ValidateAll(sections);
        foreach (var r in results)
            ValidationResults.Add(ValidationItem.FromResult(r));

        this.RaisePropertyChanged(nameof(HasErrors));
        StatusText = results.Count == 0 ? "验证通过" : $"验证: {results.Count} 个问题";
    }

    /// <summary>订阅所有 Section（含 Composite 子项）的 ConfigValueChanged 事件</summary>
    private void SubscribeAllSections()
    {
        foreach (var section in _baseConfiguration.Sections)
            SubscribeSection(section);
    }

    private void SubscribeSection(IConfigure section)
    {
        if (section is ConfigureBase configBase)
            configBase.ConfigValueChanged += OnConfigValueChanged;

        if (section is ICompositeConfigure composite)
            foreach (var child in composite.GetItems())
                SubscribeSection(child);
    }

    private void OnConfigValueChanged(object? sender, ConfigValueChangedEventArgs e)
    {
        if (_isUndoRedoing) return;
        if (sender is IConfigure section)
            _undoRedo.RecordChange(section, e.PropertyName, e.OldValue, e.NewValue);
        SyncUndoRedoState();
    }

    private void SyncUndoRedoState()
    {
        CanUndo = _undoRedo.CanUndo;
        CanRedo = _undoRedo.CanRedo;
        this.RaisePropertyChanged(nameof(UndoStackDepth));
    }

    private void RefreshSnapshotList()
    {
        SnapshotList.Clear();
        foreach (var snapshot in _snapshotService.Snapshots)
            SnapshotList.Add(SnapshotItem.FromSnapshot(snapshot));
    }

    private void RebuildBaseTree()
    {
        this.RaisePropertyChanged(nameof(BaseSections));
        if (SelectedSection == null || !BaseSections.Contains(SelectedSection))
            SelectedSection = BaseSections.FirstOrDefault();
    }
}
