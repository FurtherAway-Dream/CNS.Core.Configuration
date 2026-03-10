using System.Collections.ObjectModel;
using System.Reactive;
using System.Windows.Input;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Audit;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.ChangeDetection;
using CNS.Core.Configuration.Demo.Services;
using CNS.Core.Configuration.Demo.ViewModels.Items;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Recipe;
using CNS.Core.Configuration.Serialization;
using ReactiveUI;

namespace CNS.Core.Configuration.Demo.ViewModels;

/// <summary>
/// Recipe 配置页面 ViewModel — RecipeLibrary 全生命周期
/// </summary>
public class RecipeConfigViewModel : ReactiveObject
{
    private readonly RecipeLibrary _recipeLibrary;
    private readonly ConfigureSerializer _serializer;
    private readonly ConfigurationPathOptions _pathOptions;
    private readonly IRecipeConfiguration _recipeConfiguration;
    private readonly FileAuditTrailService? _auditTrail;
    private readonly ConfigUndoRedoService _undoRedo;
    private readonly IFileDialogService _fileDialog;

    private string _newRecipeName = "Recipe_001";
    private string _newRecipeDescription = string.Empty;
    private string _newRecipeVersion = "1.0";
    private string _newRecipeCategory = "AOI";
    private string _filterText = string.Empty;
    private string _statusText = "就绪";
    private RecipeListItem? _selectedRecipe;
    private IConfigure? _selectedSection;
    private object? _selectedObject;
    private bool _canUndo;
    private bool _canRedo;
    private bool _isUndoRedoing;

    /// <summary>初始化 RecipeConfigViewModel。</summary>
    public RecipeConfigViewModel(
        RecipeLibrary recipeLibrary,
        ConfigureSerializer serializer,
        IRecipeConfiguration recipeConfiguration,
        ConfigurationPathOptions pathOptions,
        ConfigUndoRedoService undoRedo,
        IFileDialogService fileDialog,
        FileAuditTrailService? auditTrail = null)
    {
        _recipeLibrary = recipeLibrary;
        _serializer = serializer;
        _recipeConfiguration = recipeConfiguration;
        _pathOptions = pathOptions;
        _undoRedo = undoRedo;
        _fileDialog = fileDialog;
        _auditTrail = auditTrail;

        var canUndoObs = this.WhenAnyValue(x => x.CanUndo);
        var canRedoObs = this.WhenAnyValue(x => x.CanRedo);

        CreateRecipeCommand = ReactiveCommand.CreateFromTask(OnCreateRecipeAsync);
        DeleteRecipeCommand = ReactiveCommand.CreateFromTask(OnDeleteRecipeAsync);
        CopyRecipeCommand = ReactiveCommand.CreateFromTask(OnCopyRecipeAsync);
        SaveRecipeCommand = ReactiveCommand.CreateFromTask(OnSaveRecipeAsync);
        ExportRecipeCommand = ReactiveCommand.CreateFromTask(OnExportRecipeAsync);
        ImportRecipeCommand = ReactiveCommand.CreateFromTask(OnImportRecipeAsync);
        RenameRecipeCommand = ReactiveCommand.CreateFromTask(OnRenameRecipeAsync);
        ViewHistoryCommand = ReactiveCommand.CreateFromTask(OnViewHistoryAsync);
        FilterCommand = ReactiveCommand.Create(OnFilter);
        RestoreDefaultCommand = ReactiveCommand.Create(OnRestoreDefault);
        RefreshListCommand = ReactiveCommand.Create(OnRefreshList);
        UndoCommand = ReactiveCommand.Create(OnUndo, canUndoObs);
        RedoCommand = ReactiveCommand.Create(OnRedo, canRedoObs);

        // 切换配方时自动刷新修改历史（仅当前配方）
        this.WhenAnyValue(x => x.SelectedRecipe)
            .Subscribe(recipe => { _ = LoadHistoryForCurrentRecipeAsync(); });

        RefreshRecipeList();
        RebuildRecipeTree();
        SubscribeAllSections();
    }

    /// <summary>新配方名称</summary>
    public string NewRecipeName
    {
        get => _newRecipeName;
        set => this.RaiseAndSetIfChanged(ref _newRecipeName, value);
    }

    /// <summary>新配方描述</summary>
    public string NewRecipeDescription
    {
        get => _newRecipeDescription;
        set => this.RaiseAndSetIfChanged(ref _newRecipeDescription, value);
    }

    /// <summary>新配方版本</summary>
    public string NewRecipeVersion
    {
        get => _newRecipeVersion;
        set => this.RaiseAndSetIfChanged(ref _newRecipeVersion, value);
    }

    /// <summary>新配方分类</summary>
    public string NewRecipeCategory
    {
        get => _newRecipeCategory;
        set => this.RaiseAndSetIfChanged(ref _newRecipeCategory, value);
    }

    /// <summary>过滤文本</summary>
    public string FilterText
    {
        get => _filterText;
        set => this.RaiseAndSetIfChanged(ref _filterText, value);
    }

    /// <summary>操作状态</summary>
    public string StatusText
    {
        get => _statusText;
        set => this.RaiseAndSetIfChanged(ref _statusText, value);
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

    /// <summary>选中的配方</summary>
    public RecipeListItem? SelectedRecipe
    {
        get => _selectedRecipe;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedRecipe, value);
            _ = SwitchRecipeAsync(value);
        }
    }

    /// <summary>配方列表</summary>
    public ObservableCollection<RecipeListItem> RecipeList { get; } = new();

    /// <summary>创建配方命令</summary>
    public ReactiveCommand<Unit, Unit> CreateRecipeCommand { get; }

    /// <summary>删除配方命令</summary>
    public ReactiveCommand<Unit, Unit> DeleteRecipeCommand { get; }

    /// <summary>复制配方命令</summary>
    public ReactiveCommand<Unit, Unit> CopyRecipeCommand { get; }

    /// <summary>保存配方命令</summary>
    public ReactiveCommand<Unit, Unit> SaveRecipeCommand { get; }

    /// <summary>导出配方命令</summary>
    public ReactiveCommand<Unit, Unit> ExportRecipeCommand { get; }

    /// <summary>过滤命令</summary>
    public ReactiveCommand<Unit, Unit> FilterCommand { get; }

    /// <summary>恢复默认值命令</summary>
    public ReactiveCommand<Unit, Unit> RestoreDefaultCommand { get; }

    /// <summary>撤销命令</summary>
    public ReactiveCommand<Unit, Unit> UndoCommand { get; }

    /// <summary>重做命令</summary>
    public ReactiveCommand<Unit, Unit> RedoCommand { get; }

    /// <summary>刷新列表命令</summary>
    public ReactiveCommand<Unit, Unit> RefreshListCommand { get; }

    /// <summary>导入配方命令</summary>
    public ReactiveCommand<Unit, Unit> ImportRecipeCommand { get; }

    /// <summary>重命名配方命令</summary>
    public ReactiveCommand<Unit, Unit> RenameRecipeCommand { get; }

    /// <summary>查看修改历史命令</summary>
    public ReactiveCommand<Unit, Unit> ViewHistoryCommand { get; }

    /// <summary>配方对象树。</summary>
    public IReadOnlyList<IConfigure> RecipeSections => _recipeConfiguration.Sections;

    /// <summary>参数修改历史条目。</summary>
    public ObservableCollection<HistoryItem> HistoryEntries { get; } = new();

    /// <summary>历史面板标题（显示当前配方名称）。</summary>
    public string HistoryTitle => SelectedRecipe == null
        ? "参数修改历史（请先选择配方）"
        : $"参数修改历史 — {SelectedRecipe.DisplayName}";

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

    private async Task OnCreateRecipeAsync()
    {
        try
        {
            var metadata = new RecipeMetadata
            {
                RecipeId = Guid.NewGuid().ToString("N")[..8],
                DisplayName = NewRecipeName,
                Description = NewRecipeDescription,
                Version = NewRecipeVersion,
                Category = NewRecipeCategory,
                CreatedBy = "DemoUser",
                ModifiedBy = "DemoUser",
            };


            var result = await _recipeLibrary.CreateAsync(metadata, _recipeConfiguration.Sections);
            StatusText = result.IsSuccess ? $"已创建: {metadata.DisplayName}" : $"失败: {result.Message}";
            if (result.IsSuccess) await RecordAuditAsync("Create", metadata.RecipeId, $"创建配方: {metadata.DisplayName}");
            RefreshRecipeList();
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnDeleteRecipeAsync()
    {
        if (SelectedRecipe == null) { StatusText = "未选择配方"; return; }
        try
        {
            var result = await _recipeLibrary.DeleteAsync(SelectedRecipe.RecipeId);
            StatusText = result.IsSuccess ? $"已删除: {SelectedRecipe.DisplayName}" : $"失败: {result.Message}";
            if (result.IsSuccess) await RecordAuditAsync("Delete", SelectedRecipe.RecipeId, $"删除配方: {SelectedRecipe.DisplayName}");
            RefreshRecipeList();
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnCopyRecipeAsync()
    {
        if (SelectedRecipe == null) { StatusText = "未选择配方"; return; }
        try
        {
            var metadata = new RecipeMetadata
            {
                RecipeId = Guid.NewGuid().ToString("N")[..8],
                DisplayName = $"{SelectedRecipe.DisplayName}_Copy",
                Description = $"Copied from {SelectedRecipe.DisplayName}",
                Version = SelectedRecipe.Version,
                Category = SelectedRecipe.Category,
                CreatedBy = "DemoUser",
                ModifiedBy = "DemoUser",
            };

            // 复制数据文件：先读取源配方节，再以新 ID 保存
            var sourceFilePath = _recipeLibrary.GetFullPath(SelectedRecipe.RecipeId);
            var result = await _recipeLibrary.CreateAsync(metadata, _recipeConfiguration.Sections);
            if (result.IsSuccess && File.Exists(sourceFilePath))
            {
                var destFilePath = _recipeLibrary.GetFullPath(metadata.RecipeId);
                if (!File.Exists(destFilePath))
                    File.Copy(sourceFilePath, destFilePath, overwrite: false);
            }

            StatusText = result.IsSuccess ? $"已拷贝为: {metadata.DisplayName}" : $"失败: {result.Message}";
            if (result.IsSuccess) await RecordAuditAsync("Copy", metadata.RecipeId, $"从 {SelectedRecipe.DisplayName} 拷贝");
            RefreshRecipeList();
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnSaveRecipeAsync()
    {
        try
        {
            var currentId = _recipeConfiguration.CurrentRecipeId;
            var filePath = _recipeLibrary.GetFullPath(currentId);
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            var result = await _serializer.SerializeAllAsync(filePath, _recipeConfiguration.Sections);
            StatusText = result.IsSuccess ? $"配方已保存: {currentId}" : $"保存失败: {result.Message}";
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnExportRecipeAsync()
    {
        if (SelectedRecipe == null) { StatusText = "未选择配方"; return; }
        try
        {
            var defaultName = $"{SelectedRecipe.DisplayName}.json";
            var path = await _fileDialog.PickSaveFileAsync(
                defaultName,
                _pathOptions.RecipePath,
                "JSON 配方文件",
                "json");

            if (path == null) { StatusText = "已取消导出"; return; }

            var result = await _recipeLibrary.ExportAsync(SelectedRecipe.RecipeId, path);
            StatusText = result.IsSuccess ? $"已导出至: {path}" : $"导出失败: {result.Message}";
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private void OnFilter() => RefreshRecipeList();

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
                foreach (var section in _recipeConfiguration.Sections)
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
        try { _undoRedo.Undo(); }
        finally { _isUndoRedoing = false; }
        SyncUndoRedoState();
        StatusText = $"撤销 (栈深度: {UndoStackDepth})";
    }

    private void OnRedo()
    {
        _isUndoRedoing = true;
        try { _undoRedo.Redo(); }
        finally { _isUndoRedoing = false; }
        SyncUndoRedoState();
        StatusText = $"重做 (栈深度: {UndoStackDepth})";
    }

    private void OnRefreshList() => RefreshRecipeList();

    private async Task OnImportRecipeAsync()
    {
        try
        {
            var path = await _fileDialog.PickOpenFileAsync(
                _pathOptions.RecipePath,
                "JSON 配方文件",
                "json");

            if (path == null) { StatusText = "已取消导入"; return; }

            var result = await _recipeLibrary.ImportAsync(path);
            StatusText = result.IsSuccess
                ? $"已导入配方: {Path.GetFileName(path)}"
                : $"导入失败: {result.Message}";
            RefreshRecipeList();
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnRenameRecipeAsync()
    {
        if (SelectedRecipe == null) { StatusText = "未选择配方"; return; }
        if (string.IsNullOrWhiteSpace(NewRecipeName)) { StatusText = "请输入新名称"; return; }

        try
        {
            var newName = NewRecipeName;
            var newDesc = NewRecipeDescription;
            var result = await _recipeLibrary.UpdateMetadataAsync(
                SelectedRecipe.RecipeId,
                meta =>
                {
                    meta.DisplayName = newName;
                    meta.Description = newDesc;
                    meta.ModifiedBy = "DemoUser";
                });
            StatusText = result.IsSuccess
                ? $"已重命名为: {newName}"
                : $"失败: {result.Message}";
            RefreshRecipeList();
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private async Task OnViewHistoryAsync() => await LoadHistoryForCurrentRecipeAsync();

    /// <summary>加载当前选中配方的修改历史（切换配方时自动调用）。</summary>
    private async Task LoadHistoryForCurrentRecipeAsync()
    {
        HistoryEntries.Clear();
        this.RaisePropertyChanged(nameof(HistoryTitle));

        if (SelectedRecipe == null) return;

        if (_auditTrail == null)
        {
            StatusText = "审计服务不可用";
            return;
        }

        try
        {
            var queryResult = await _auditTrail.QueryByRecipeAsync(SelectedRecipe.RecipeId);
            if (!queryResult.IsSuccess)
            {
                StatusText = $"查询失败: {queryResult.Message}";
                return;
            }

            foreach (var entry in queryResult.Content.OrderByDescending(e => e.Timestamp))
                HistoryEntries.Add(HistoryItem.FromAuditEntry(entry));
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private void RefreshRecipeList()
    {
        RecipeList.Clear();
        var recipes = string.IsNullOrWhiteSpace(FilterText)
            ? _recipeLibrary.AllRecipes.Where(m => !m.IsDeleted)
            : _recipeLibrary.Query(m =>
                !m.IsDeleted &&
                (m.DisplayName.Contains(FilterText, StringComparison.OrdinalIgnoreCase) ||
                 m.Category.Contains(FilterText, StringComparison.OrdinalIgnoreCase)));

        foreach (var meta in recipes)
        {
            RecipeList.Add(RecipeListItem.FromMetadata(meta));
        }
    }

    private async Task SwitchRecipeAsync(RecipeListItem? item)
    {
        if (item == null) return;

        var filePath = _recipeLibrary.GetFullPath(item.RecipeId);
        var result = await _recipeConfiguration.SwitchAsync(item.RecipeId, filePath);
        if (!result.IsSuccess)
        {
            StatusText = $"切换失败: {result.Message}";
            return;
        }

        _undoRedo.ClearHistory();
        SyncUndoRedoState();
        SubscribeAllSections();
        RebuildRecipeTree();
        StatusText = $"已切换配方: {item.DisplayName}";
    }

    private void RebuildRecipeTree()
    {
        this.RaisePropertyChanged(nameof(RecipeSections));
        if (SelectedSection == null || !RecipeSections.Contains(SelectedSection))
            SelectedSection = RecipeSections.FirstOrDefault();
    }

    private void SubscribeAllSections()
    {
        foreach (var section in _recipeConfiguration.Sections)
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
        {
            _undoRedo.RecordChange(section, e.PropertyName, e.OldValue, e.NewValue);
            var oldValue = e.OldValue?.ToString() ?? "(null)";
            var newValue = e.NewValue?.ToString() ?? "(null)";
            _ = RecordAuditAsync(
                "ParamChange",
                _recipeConfiguration.CurrentRecipeId,
                $"{section.Name}.{e.PropertyName}: {oldValue} -> {newValue}");
        }
        SyncUndoRedoState();
    }

    private void SyncUndoRedoState()
    {
        CanUndo = _undoRedo.CanUndo;
        CanRedo = _undoRedo.CanRedo;
        this.RaisePropertyChanged(nameof(UndoStackDepth));
    }

    private async Task RecordAuditAsync(string action, string recipeId, string description)
    {
        if (_auditTrail == null) return;
        try
        {
            var entry = new AuditEntry
            {
                OperatorId = "DemoUser",
                Action = action,
                RecipeId = recipeId,
                Description = description,
            };
            await _auditTrail.RecordAsync(entry);
        }
        catch (Exception ex)
        {
            StatusText = $"{StatusText}（审计记录失败: {ex.Message}）";
        }
    }
}
