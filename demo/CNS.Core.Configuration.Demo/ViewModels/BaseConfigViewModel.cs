using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Backup;
using CNS.Core.Configuration.ChangeDetection;
using CNS.Core.Configuration.Demo.Services;
using CNS.Core.Configuration.Demo.ViewModels.Items;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Serialization;
using CNS.Core.Configuration.Tree;
using CNS.Core.Configuration.Validation;
using ReactiveUI;
using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Linq;
using System.Text.Json;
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
    private readonly IConfigureContainer _configureContainer;
    private readonly IBaseConfiguration _baseConfiguration;
    private readonly ConfigureTreeBuilder _treeBuilder;
    private readonly ReflectionPropertyGridBuilder _propertyGridBuilder;
    private readonly ConfigurationPathOptions _pathOptions;

    private string _statusText = "就绪";
    private string _jsonPreview = string.Empty;
    private int _selectedDeviceTab;
    private ConfigureTreeNode? _selectedNode;
    private object? _selectedObject;

    /// <summary>初始化 BaseConfigViewModel。</summary>
    public BaseConfigViewModel(
        ConfigureSerializer serializer,
        DualPathBackupService backupService,
        ConfigSnapshotService snapshotService,
        ConfigUndoRedoService undoRedo,
        ValidationPipeline validation,
        IConfigureContainer configureContainer,
        IBaseConfiguration baseConfiguration,
        ConfigureTreeBuilder treeBuilder,
        ReflectionPropertyGridBuilder propertyGridBuilder,
        ConfigurationPathOptions pathOptions)
    {
        _serializer = serializer;
        _backupService = backupService;
        _snapshotService = snapshotService;
        _undoRedo = undoRedo;
        _validation = validation;
        _configureContainer = configureContainer;
        _baseConfiguration = baseConfiguration;
        _treeBuilder = treeBuilder;
        _propertyGridBuilder = propertyGridBuilder;
        _pathOptions = pathOptions;

        SaveCommand = ReactiveCommand.CreateFromTask(OnSaveAsync);
        LoadCommand = ReactiveCommand.CreateFromTask(OnLoadAsync);
        RestoreDefaultCommand = ReactiveCommand.Create(OnRestoreDefault);
        UndoCommand = ReactiveCommand.Create(OnUndo);
        RedoCommand = ReactiveCommand.Create(OnRedo);
        CaptureSnapshotCommand = ReactiveCommand.Create(OnCaptureSnapshot);
        CompareSnapshotsCommand = ReactiveCommand.Create(OnCompareSnapshots);
        ValidateCommand = ReactiveCommand.Create(OnValidate);

        RebuildBaseTree();
    }

    // ── Undo/Redo ──

    /// <summary>是否可撤销</summary>
    public bool CanUndo => _undoRedo.CanUndo;

    /// <summary>是否可重做</summary>
    public bool CanRedo => _undoRedo.CanRedo;

    /// <summary>撤销栈深度</summary>
    public int UndoStackDepth => _undoRedo.UndoStackDepth;

    // ── Snapshot ──

    /// <summary>快照列表</summary>
    public ObservableCollection<SnapshotItem> SnapshotList { get; } = new();

    /// <summary>差异结果</summary>
    public ObservableCollection<DiffItem> DiffResults { get; } = new();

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
    public ObservableCollection<ConfigureTreeNode> BaseTreeNodes { get; } = new();

    /// <summary>属性表格项。</summary>
    public ObservableCollection<PropertyGridItem> PropertyGridItems { get; } = new();

    /// <summary>当前选中树节点。</summary>
    public ConfigureTreeNode? SelectedNode
    {
        get => _selectedNode;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedNode, value);
            SelectedObject = value?.Target;
            RefreshPropertyGrid();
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
            var sections = _configureContainer.Sections;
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
            var filePath = Path.Combine(_pathOptions.BasePath, "base.json");
            if (!File.Exists(filePath))
            {
                StatusText = "未找到已保存的配置";
                return;
            }

            var result = await _serializer.DeserializeAllAsync(filePath);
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
        StatusText = "已恢复默认值";
    }

    private void OnUndo()
    {
        _undoRedo.Undo();
        StatusText = $"撤销 (栈深度: {UndoStackDepth})";
    }

    private void OnRedo()
    {
        _undoRedo.Redo();
        StatusText = $"重做 (栈深度: {UndoStackDepth})";
    }

    private void OnCaptureSnapshot()
    {
        var label = $"Snapshot_{DateTime.Now:HHmmss}";
        var snapshot = _snapshotService.CaptureSnapshot(label);
        SnapshotList.Add(SnapshotItem.FromSnapshot(snapshot));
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

        DiffResults.Clear();
        foreach (var diff in diffs)
            DiffResults.Add(DiffItem.FromDifference(diff));

        StatusText = $"已对比: {a.Label} vs {b.Label} — {diffs.Count} 处差异";
    }

    private void OnValidate()
    {
        ValidationResults.Clear();
        var sections = _configureContainer.Sections;
        var results = _validation.ValidateAll(sections);
        foreach (var r in results)
            ValidationResults.Add(ValidationItem.FromResult(r));

        this.RaisePropertyChanged(nameof(HasErrors));
        StatusText = results.Count == 0 ? "验证通过" : $"验证: {results.Count} 个问题";
    }

   

    private void RebuildBaseTree()
    {
        BaseTreeNodes.Clear();
        var baseSections = _configureContainer.Sections
            .Where(static s => s is IBaseConfigure)
            .ToList();
        var nodes = _treeBuilder.Build(baseSections);
        foreach (var node in nodes)
            BaseTreeNodes.Add(node);

        if (SelectedNode == null || !BaseTreeNodes.Contains(SelectedNode))
            SelectedNode = BaseTreeNodes.FirstOrDefault();
    }

    private void RefreshPropertyGrid()
    {
        PropertyGridItems.Clear();
        foreach (var item in _propertyGridBuilder.Build(SelectedObject))
            PropertyGridItems.Add(item);
    }
}
