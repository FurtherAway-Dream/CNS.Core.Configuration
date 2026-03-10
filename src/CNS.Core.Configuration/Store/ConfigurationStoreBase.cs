using System.Collections.Concurrent;
using System.Reflection;
using CNS.Core.Abstractions;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Configuration.Serialization;
using CNS.Core.Result;
using Microsoft.Extensions.Logging;

namespace CNS.Core.Configuration.Store;

/// <summary>
/// 配置存储抽象基类 — Base 和 Recipe 共享
/// </summary>
public abstract class ConfigurationStoreBase : IConfigurationStore
{
    private readonly ILogger _logger;
    private readonly List<IConfigure> _sections = new();
    private readonly ConcurrentDictionary<Type, List<IConfigure>> _typeCache = new();
    private readonly object _lock = new();

    /// <summary>序列化器</summary>
    protected IConfigureSerializer Serializer { get; }

    /// <summary>可选的对象映射器（优先于反射拷贝）</summary>
    protected IObjectMapper? Mapper { get; }

    /// <inheritdoc />
    public string FilePath { get; }

    /// <inheritdoc />
    public abstract ConfigurationTier Tier { get; }

    /// <summary>
    /// 初始化存储基类
    /// </summary>
    protected ConfigurationStoreBase(string filePath, IConfigureSerializer serializer, IObjectMapper? mapper = null, ILogger? logger = null)
    {
        FilePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        Serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        Mapper = mapper;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger(GetType());
    }

    /// <inheritdoc />
    public IReadOnlyList<IConfigure> Sections
    {
        get
        {
            lock (_lock) return _sections.ToList();
        }
    }

    /// <inheritdoc />
    public IConfigure? this[Guid key]
    {
        get
        {
            lock (_lock) return _sections.FirstOrDefault(s => s.Key == key);
        }
    }

    /// <inheritdoc />
    public T? Get<T>(int index = 0) where T : class, IConfigure
    {
        var all = GetAll<T>();
        return index < all.Count ? all[index] : null;
    }

    /// <inheritdoc />
    public IReadOnlyList<T> GetAll<T>() where T : class, IConfigure
    {
        // S4: 使用 Flatten() 递归搜索，确保复合子节点也可被查询
        var allFlattened = Flatten();
        return allFlattened.OfType<T>().ToList();
    }

    /// <inheritdoc />
    public IReadOnlyList<IConfigure> Flatten()
    {
        var result = new List<IConfigure>();
        lock (_lock)
        {
            foreach (var section in _sections)
            {
                result.Add(section);
                if (section is ICompositeConfigure composite)
                {
                    FlattenRecursive(composite.GetItems(), result);
                }
            }
        }
        return result;
    }

    private static void FlattenRecursive(IReadOnlyList<IConfigure> items, List<IConfigure> result)
    {
        foreach (var item in items)
        {
            result.Add(item);
            if (item is ICompositeConfigure composite)
            {
                FlattenRecursive(composite.GetItems(), result);
            }
        }
    }

    /// <inheritdoc />
    public bool TryGet<T>(out T? result, int index = 0) where T : class, IConfigure
    {
        result = Get<T>(index);
        return result != null;
    }

    /// <inheritdoc />
    public bool Contains(Guid key)
    {
        lock (_lock) return _sections.Any(s => s.Key == key);
    }

    /// <inheritdoc />
    public void Register(IConfigure section)
    {
        lock (_lock)
        {
            // 移除同 Key 的旧节
            _sections.RemoveAll(s => s.Key == section.Key);
            _sections.Add(section);
        }
        InvalidateCache();
        _logger.LogDebug("注册配置节: {Name} [{Key}]", section.Name, section.Key);
    }

    /// <inheritdoc />
    public bool Remove(Guid key)
    {
        bool removed;
        lock (_lock)
        {
            removed = _sections.RemoveAll(s => s.Key == key) > 0;
        }
        if (removed) InvalidateCache();
        return removed;
    }

    /// <inheritdoc />
    public void InvalidateCache() => _typeCache.Clear();

    /// <summary>
    /// 属性映射：优先使用 IObjectMapper，ICompositeConfigure 或无 mapper 时回退到 CopyProperties
    /// </summary>
    protected void MapProperties(object source, object destination)
    {
        if (source is ICompositeConfigure sourceComposite
            && destination is ICompositeConfigure destinationComposite)
        {
            Base.ConfigureCloner.CopyProperties(source, destination);
            MapCompositeItems(sourceComposite, destinationComposite);
            return;
        }

        // Mapster 模块仅为 ConfigureBase 派生类型注册同类型映射规则。
        if (Mapper != null && source is Base.ConfigureBase && destination is Base.ConfigureBase)
        {
            Mapper.Map(source, destination);
        }
        else
        {
            Base.ConfigureCloner.CopyProperties(source, destination);
        }
    }

    private void MapCompositeItems(ICompositeConfigure sourceComposite, ICompositeConfigure destinationComposite)
    {
        // Replace 策略：整体清空后克隆源集合
        var strategy = sourceComposite.GetType().GetCustomAttribute<CollectionMapAttribute>()?.Strategy;
        if (strategy == CollectionMapStrategy.Replace)
        {
            destinationComposite.ClearItems();
            foreach (var sourceItem in sourceComposite.GetItems())
            {
                var cloned = (sourceItem as Base.ConfigureBase)?.Clone() ?? sourceItem;
                destinationComposite.AddItem(cloned);
            }
            return;
        }

        var sourceItems = sourceComposite.GetItems().ToList();
        var destinationItems = destinationComposite.GetItems().ToList();

        if (HasDuplicateKeys(sourceItems) || HasDuplicateKeys(destinationItems))
        {
            MapCompositeItemsByIndex(sourceItems, destinationItems, destinationComposite);
            return;
        }

        var destinationByKey = new Dictionary<Guid, IConfigure>(destinationItems.Count);
        foreach (var destinationItem in destinationItems)
            if(!destinationByKey.ContainsKey(destinationItem.Key))
            destinationByKey.Add(destinationItem.Key, destinationItem);

        var sourceKeys = new HashSet<Guid>();
        foreach (var sourceItem in sourceItems)
        {
            sourceKeys.Add(sourceItem.Key);
            if (destinationByKey.TryGetValue(sourceItem.Key, out var destinationItem))
            {
                MapProperties(sourceItem, destinationItem);
                continue;
            }

            destinationComposite.AddItem(sourceItem);
        }

        foreach (var destinationItem in destinationItems.Where(i => !sourceKeys.Contains(i.Key)))
            _logger.LogWarning("映射复合子项时发现孤立项（Key={Key}，Name={Name}），已保留（不删除 live DI 对象）",
                destinationItem.Key, destinationItem.Name);
    }

    private void MapCompositeItemsByIndex(
        IReadOnlyList<IConfigure> sourceItems,
        IReadOnlyList<IConfigure> destinationItems,
        ICompositeConfigure destinationComposite)
    {
        var commonCount = Math.Min(sourceItems.Count, destinationItems.Count);
        for (var i = 0; i < commonCount; i++)
            MapProperties(sourceItems[i], destinationItems[i]);

        for (var i = commonCount; i < sourceItems.Count; i++)
            destinationComposite.AddItem(sourceItems[i]);

        // C5（Index 路径一致性）：源比目标少时，保留孤立项，仅记录警告
        for (var i = sourceItems.Count; i < destinationItems.Count; i++)
            _logger.LogWarning("Index 路径映射复合子项时发现孤立项（Index={Index}，Name={Name}），已保留（不删除 live DI 对象）",
                i, destinationItems[i].Name);
    }

    private static bool HasDuplicateKeys(IReadOnlyList<IConfigure> items)
    {
        var keys = new HashSet<Guid>();
        foreach (var item in items)
        {
            if (!keys.Add(item.Key))
                return true;
        }

        return false;
    }

    /// <inheritdoc />
    public virtual async Task<RecordResult> SaveAsync(CancellationToken ct = default)
    {
        try
        {
            IReadOnlyList<IConfigure> snapshot;
            lock (_lock) { snapshot = _sections.ToList(); }

            var result = await Serializer.SerializeAllAsync(FilePath, snapshot, ct).ConfigureAwait(false);
            if (!result.IsSuccess)
                return RecordResult.CreateFailed(result.Message);

            _logger.LogInformation("保存配置: {FilePath}, {Count} 个配置节", FilePath, snapshot.Count);
            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存配置失败: {FilePath}", FilePath);
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public virtual async Task<RecordResult> LoadAsync(CancellationToken ct = default)
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                _logger.LogWarning("配置文件不存在，使用默认值: {FilePath}", FilePath);
                return RecordResult.CreateSuccess();
            }

            // S1: 在反序列化前注册所有已知类型，避免 ResolveType 降级为运行时程序集扫描
            RegisterKnownTypes();

            var result = await Serializer.DeserializeAllAsync(FilePath, ct).ConfigureAwait(false);
            if (!result.IsSuccess)
                return RecordResult.CreateFailed(result.Message);

            var report = result.Content!;

            // S2: 记录反序列化警告（序列化器已在内部 Log，这里也在 Store 层记录一次供统计）
            if (report.SkippedSections > 0)
                _logger.LogWarning("加载配置时跳过了 {Count} 个无法解析的节: {FilePath}", report.SkippedSections, FilePath);

            ApplySections(report.Sections);

            _logger.LogInformation("加载配置: {FilePath}, {Count} 个配置节, {Warnings} 个警告",
                FilePath, report.Sections.Count, report.Warnings.Count);

            // S3: 通知所有实现 IPostLoadHandler 的配置节
            NotifyPostLoad(Tier);

            return RecordResult.CreateSuccess();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载配置失败: {FilePath}", FilePath);
            return RecordResult.CreateFailed(ex.Message);
        }
    }

    /// <summary>
    /// S1: 将当前 Store 中所有已注册节（及其子树）的类型预注册到序列化器，
    /// 确保反序列化时 ResolveType 不会因程序集未缓存而静默跳过节。
    /// </summary>
    protected void RegisterKnownTypes()
    {
        var types = Flatten()
            .Select(s => s.GetType())
            .Distinct();
        Serializer.RegisterTypes(types);
    }

    /// <summary>
    /// 将一批来自文件的配置节映射到当前已注册的 live 对象（保持指针稳定）。
    /// 找不到对应 Key 的新节直接注册入 Store。
    /// 此方法由 LoadAsync 和 RecipeConfiguration.SwitchAsync 共用，
    /// 确保两条路径行为一致。
    /// </summary>
    protected void ApplySections(IReadOnlyList<IConfigure> sourceSections)
    {
        lock (_lock)
        {
            foreach (var section in sourceSections)
            {
                var existing = _sections.FirstOrDefault(s => s.Key == section.Key);
                if (existing != null)
                {
                    // 已注册的节：原地映射属性，保持对象引用不变
                    MapProperties(section, existing);
                }
                else
                {
                    // 新节（文件中存在但未在 DI 注册）：直接加入 Store
                    _sections.Add(section);
                }
            }
        }
        InvalidateCache();
    }

    /// <summary>S3: 通知所有实现 IPostLoadHandler 的配置节（递归）</summary>
    protected void NotifyPostLoad(ConfigurationTier tier)
    {
        foreach (var item in Flatten())
        {
            if (item is IPostLoadHandler handler)
            {
                try { handler.OnAfterLoad(tier); }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "IPostLoadHandler.OnAfterLoad 抛出异常: {Type}", item.GetType().Name);
                }
            }
        }
    }
}
