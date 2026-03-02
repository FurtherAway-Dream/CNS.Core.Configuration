using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Linq;
using System.Windows.Input;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Audit;
using CNS.Core.Configuration.Demo.Services;
using CNS.Core.Configuration.Demo.ViewModels.Items;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Recipe;
using CNS.Core.Configuration.Serialization;
using CNS.Core.Configuration.Tree;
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
    private readonly IConfigureContainer _configureContainer;
    private readonly IRecipeConfiguration _recipeConfiguration;
    private readonly ConfigureTreeBuilder _treeBuilder;
    private readonly ReflectionPropertyGridBuilder _propertyGridBuilder;
    private readonly FileAuditTrailService? _auditTrail;

    private string _newRecipeName = "Recipe_001";
    private string _newRecipeDescription = string.Empty;
    private string _newRecipeVersion = "1.0";
    private string _newRecipeCategory = "AOI";
    private string _filterText = string.Empty;
    private string _statusText = "就绪";
    private RecipeListItem? _selectedRecipe;
    private ConfigureTreeNode? _selectedNode;
    private object? _selectedObject;

    /// <summary>初始化 RecipeConfigViewModel。</summary>
    public RecipeConfigViewModel(
        RecipeLibrary recipeLibrary,
        ConfigureSerializer serializer,
        IConfigureContainer configureContainer,
        IRecipeConfiguration recipeConfiguration,
        ConfigureTreeBuilder treeBuilder,
        ReflectionPropertyGridBuilder propertyGridBuilder,
        ConfigurationPathOptions pathOptions,
        FileAuditTrailService? auditTrail = null)
    {
        _recipeLibrary = recipeLibrary;
        _serializer = serializer;
        _configureContainer = configureContainer;
        _recipeConfiguration = recipeConfiguration;
        _treeBuilder = treeBuilder;
        _propertyGridBuilder = propertyGridBuilder;
        _pathOptions = pathOptions;
        _auditTrail = auditTrail;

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

        RefreshRecipeList();
        RebuildRecipeTree();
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

    /// <summary>刷新列表命令</summary>
    public ReactiveCommand<Unit, Unit> RefreshListCommand { get; }

    /// <summary>导入配方命令</summary>
    public ReactiveCommand<Unit, Unit> ImportRecipeCommand { get; }

    /// <summary>重命名配方命令</summary>
    public ReactiveCommand<Unit, Unit> RenameRecipeCommand { get; }

    /// <summary>查看修改历史命令</summary>
    public ReactiveCommand<Unit, Unit> ViewHistoryCommand { get; }

    /// <summary>配方对象树。</summary>
    public ObservableCollection<ConfigureTreeNode> RecipeTreeNodes { get; } = new();

    /// <summary>属性表格项。</summary>
    public ObservableCollection<PropertyGridItem> PropertyGridItems { get; } = new();

    /// <summary>参数修改历史条目。</summary>
    public ObservableCollection<HistoryItem> HistoryEntries { get; } = new();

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


            var result = await _recipeLibrary.CreateAsync(metadata, _recipeConfiguration.Sections);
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
            var filePath = Path.Combine(_pathOptions.RecipePath, "current_recipe.json"); 
            var result = await _serializer.SerializeAllAsync(filePath, _recipeConfiguration.Sections);
            StatusText = result.IsSuccess ? "配方已保存" : $"保存失败: {result.Message}";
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
            var targetPath = Path.Combine(
                _pathOptions.RecipePath,
                $"export_{SelectedRecipe.RecipeId}.json");
            var result = await _recipeLibrary.ExportAsync(SelectedRecipe.RecipeId, targetPath);
            StatusText = result.IsSuccess ? $"已导出至: {targetPath}" : $"导出失败: {result.Message}";
        }
        catch (Exception ex)
        {
            StatusText = $"Error: {ex.Message}";
        }
    }

    private void OnFilter() => RefreshRecipeList();

    private void OnRestoreDefault()
    { 
        RefreshPropertyGrid();
        StatusText = "已恢复默认值";
    }

    private void OnRefreshList() => RefreshRecipeList();

    private async Task OnImportRecipeAsync()
    {
        try
        {
            var importDir = Path.Combine(_pathOptions.RecipePath, "import");
            if (!Directory.Exists(importDir))
            {
                StatusText = $"导入目录不存在: {importDir}";
                return;
            }

            var jsonFiles = Directory.GetFiles(importDir, "*.json");
            if (jsonFiles.Length == 0)
            {
                StatusText = "导入目录中无 JSON 文件";
                return;
            }

            var importCount = 0;
            foreach (var file in jsonFiles)
            {
                var result = await _recipeLibrary.ImportAsync(file);
                if (result.IsSuccess) importCount++;
            }

            StatusText = $"已导入 {importCount}/{jsonFiles.Length} 个配方";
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

    private async Task OnViewHistoryAsync()
    {
        HistoryEntries.Clear();

        if (_auditTrail == null)
        {
            StatusText = "审计服务不可用";
            return;
        }

        try
        {
            var recipeId = SelectedRecipe?.RecipeId;
            var queryResult = string.IsNullOrEmpty(recipeId)
                ? await _auditTrail.QueryByTimeRangeAsync(
                    DateTime.UtcNow.AddDays(-30), DateTime.UtcNow)
                : await _auditTrail.QueryByRecipeAsync(recipeId);

            if (!queryResult.IsSuccess)
            {
                StatusText = $"查询失败: {queryResult.Message}";
                return;
            }

            foreach (var entry in queryResult.Content.OrderByDescending(e => e.Timestamp))
                HistoryEntries.Add(HistoryItem.FromAuditEntry(entry));

            StatusText = $"已加载 {HistoryEntries.Count} 条历史记录";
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
            ? _recipeLibrary.AllRecipes
            : _recipeLibrary.Query(m =>
                m.DisplayName.Contains(FilterText, StringComparison.OrdinalIgnoreCase) ||
                m.Category.Contains(FilterText, StringComparison.OrdinalIgnoreCase));

        foreach (var meta in recipes)
        {
            RecipeList.Add(RecipeListItem.FromMetadata(meta));
        }
    }

    private async Task SwitchRecipeAsync(RecipeListItem? item)
    {
        if (item == null) return;

        var result = await _recipeConfiguration.SwitchAsync(item.RecipeId);
        if (!result.IsSuccess)
        {
            StatusText = $"切换失败: {result.Message}";
            return;
        }

        RebuildRecipeTree();
        StatusText = $"已切换配方: {item.DisplayName}";
    }

    private void RebuildRecipeTree()
    {
        RecipeTreeNodes.Clear();
        var recipeSections = _configureContainer.Sections
            .Where(static s => s is IRecipeConfigure)
            .ToList();
        var nodes = _treeBuilder.Build(recipeSections);
        foreach (var node in nodes)
            RecipeTreeNodes.Add(node);

        if (SelectedNode == null || !RecipeTreeNodes.Contains(SelectedNode))
            SelectedNode = RecipeTreeNodes.FirstOrDefault();
    }

    private void RefreshPropertyGrid()
    {
        PropertyGridItems.Clear();
        foreach (var item in _propertyGridBuilder.Build(SelectedObject))
            PropertyGridItems.Add(item);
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
        catch
        {
            // 审计记录失败不影响主操作
        }
    }
}
