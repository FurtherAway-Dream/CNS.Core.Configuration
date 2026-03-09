# CNS.Core.Configuration 核心接口清单

## IConfigure — 配置节

```csharp
public interface IConfigure : INamed, IKeyed, IVersioned
{
    new string Name { get; set; }
    void RestoreDefault(object? param = null);
}
public interface IBaseConfigure : IConfigure { }
public interface IRecipeConfigure : IConfigure { }
```

## ICompositeConfigure — 组合配置

```csharp
public interface ICompositeConfigure : IConfigure
{
    Type ItemType { get; }
    IReadOnlyList<IConfigure> GetItems();
    void AddItem(IConfigure item);
    bool RemoveItem(IConfigure item);
    void ClearItems();
}
```

## IConfigureQuery / IConfigureContainer

```csharp
public interface IConfigureQuery
{
    IConfigure? this[Guid key] { get; }
    T? Get<T>(int index = 0) where T : class, IConfigure;
    IReadOnlyList<T> GetAll<T>() where T : class, IConfigure;
    IReadOnlyList<IConfigure> Flatten();
    bool TryGet<T>(out T? result, int index = 0) where T : class, IConfigure;
    bool Contains(Guid key);
}

public interface IConfigureContainer : IConfigureQuery
{
    IReadOnlyList<IConfigure> Sections { get; }
    void Register(IConfigure section);
    bool Remove(Guid key);
}
```

## IConfigurationStore / IRecipeConfiguration

```csharp
public interface IConfigurationStore : IConfigureContainer
{
    string FilePath { get; }
    ConfigurationTier Tier { get; }
    Task<RecordResult> SaveAsync(CancellationToken ct = default);
    Task<RecordResult> LoadAsync(CancellationToken ct = default);
}

public interface IRecipeConfiguration : IConfigurationStore
{
    string CurrentRecipeId { get; }
    RecipeMetadata CurrentMetadata { get; }
    Task<RecordResult> SwitchAsync(string recipeId, CancellationToken ct = default);
    Task<RecordResult> SaveAsAsync(string newRecipeId, RecipeMetadata metadata, CancellationToken ct = default);
}
```

## IConfigureSerializer

```csharp
public interface IConfigureSerializer
{
    Task<RecordResult<SerializationReport>> SerializeAllAsync(string filePath, IReadOnlyList<IConfigure> sections, CancellationToken ct = default);
    Task<RecordResult<DeserializationReport>> DeserializeAllAsync(string filePath, CancellationToken ct = default);
    void RegisterType(Type type);
}
```

## 辅助服务接口

| 接口 | 用途 |
|------|------|
| `IValidationPipeline` | 验证管线（Critical/Error/Warning 三级） |
| `IConfigEventBus` | 配置事件总线（继承 IEventBus + BeginBatch） |
| `IConfigChangeDetector` | 变更检测（基于 CompareNETObjects） |
| `IAuditTrailService` | 审计追踪（append-only） |
| `IAccessControl` | 三级权限（Operator/Engineer/Admin） |
| `IBackupService` | 双路径备份（本地 + AppData） |
| `IConfigMigrator` | 链式版本迁移 |
| `IConfigEncryptionService` | 敏感数据加密（$enc:AES256:base64） |
| `IConfigLockService` | 生产运行时配置锁定 |
| `IConfigUndoRedoService` | 会话级撤销重做（Command 模式） |
| `IConfigSnapshotService` | 快照对比 |
| `ICrossSectionValidator` | 跨节依赖验证 |
| `IRecipeLibrary` | 配方库（CRUD + 导入导出） |
| `IConfigFormatConverter` | 格式转换（XML/CSV/SecsBinary） |
| `ISecsParameterRegistry` | SECS 参数注册表 |

## Attribute 标注

| Attribute | 用途 |
|-----------|------|
| `[ParameterRange(Min, Max, Step, Unit)]` | 参数范围元数据，自动验证 |
| `[CollectionMap(Strategy, MatchKeyProperty)]` | 集合映射策略 |
| `[ConfigureIgnore]` | 序列化时排除属性 |
| `[Sensitive(MaskStyle)]` | 敏感数据标记，自动加密存储 |
| `[SecsParameter(Id, Kind, DataType)]` | SECS/GEM 参数标注 |
