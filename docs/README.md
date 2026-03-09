# CNS.Core.Configuration

三级配置参数管理模块，为半导体/OLED 检测设备提供 System、Base、Recipe 三级配置体系。

## 三级配置体系

| 层级 | 说明 | 存储方式 | 切换 |
|------|------|----------|------|
| System | 软件平台级，section/key 模式 | `JsonFileOperation` | 不切换 |
| Base | 设备级，`IConfigure` 集合容器 | `BaseConfiguration` | 不随产品切换 |
| Recipe | 产品级，`IConfigure` 集合容器 | `RecipeConfiguration` | 按产品/批次切换 |

## 快速开始

### 安装

```xml
<!-- 主库 -->
<ProjectReference Include="..\CNS.Core.Configuration\CNS.Core.Configuration.csproj" />
<!-- Autofac 集成（文件配置注入 + 一站式服务注册） -->
<ProjectReference Include="..\CNS.Core.Configuration.Autofac\CNS.Core.Configuration.Autofac.csproj" />
<!-- MVVM 绑定层（UI 项目） -->
<ProjectReference Include="..\CNS.Core.Configuration.Mvvm\CNS.Core.Configuration.Mvvm.csproj" />
```

### DI 注册（Autofac 一站式）

```csharp
var containerBuilder = new ContainerBuilder();

// 一站式注册：核心服务 + 文件配置注入 + 容器填充器
containerBuilder.AddConfigurationModule(appConfig, devicesPath);

// 或分步注册
containerBuilder.AddConfigurationServices(appConfig);
containerBuilder.AddFileInjection(devicesPath);
containerBuilder.AddConfigureContainerPopulator();
```

### DI 注册（手动工厂方法）

```csharp
services.AddCNSConfiguration(options =>
{
    options.RootDirectory = @".\Config";
    options.FileExtension = ".json";
});
```

### 定义配置节

```csharp
// 设备级配置（不随产品切换）
public class AxisConfig : BaseConfigureBase
{
    private double _speed = 100.0;

    [ParameterRange(Min = 0, Max = 1000, Unit = "mm/s")]
    public double Speed
    {
        get => _speed;
        set { _speed = value; IsDirty = true; }
    }

    protected override void OnRestoreDefault(object? param)
    {
        _speed = 100.0;
    }
}

// 产品级配置（随配方切换）
public class InspectionConfig : RecipeConfigureBase
{
    private int _threshold = 128;

    public int Threshold
    {
        get => _threshold;
        set { _threshold = value; IsDirty = true; }
    }
}
```

### MVVM 绑定版本

```csharp
// 继承 BindableBaseConfigureBase，SetProperty 自动标脏 + 事件发布
public class AxisConfig : BindableBaseConfigureBase
{
    private double _speed = 100.0;
    public double Speed
    {
        get => _speed;
        set => SetProperty(ref _speed, value);
    }
}
```

### 序列化

```csharp
var serializer = new ConfigureSerializer();
serializer.RegisterType(typeof(AxisConfig));
serializer.RegisterType(typeof(InspectionConfig));

// 保存
await serializer.SerializeAllAsync("config.json", sections);

// 加载
var report = await serializer.DeserializeAllAsync("config.json");
if (report.IsSuccess)
{
    foreach (var section in report.Content.Sections)
        container.Register(section);
}
```

### System 层（section/key）

```csharp
var fileOp = new JsonFileOperation("system.json");
await fileOp.LoadAsync();

fileOp.SetValue("Display", "Theme", "Dark");
string theme = fileOp.GetValue<string>("Display", "Theme");

await fileOp.SaveAsync();
```

### 配方切换

```csharp
// 切换配方（对象引用不变，UI 绑定不失效）
await recipeConfig.SwitchAsync("recipe_002");

// 另存为新配方
await recipeConfig.SaveAsAsync("recipe_003", new RecipeMetadata { Name = "新配方" });
```

## 项目结构

```
CNS.Core.Configuration/
├── Abstractions/          所有接口定义
├── Base/                  核心抽象基类（ConfigureBase, Composite, List）
├── Models/                数据模型、Attribute、事件、异常
├── Serialization/         JSON 序列化（$type + $items + $ref）
├── Store/                 ConfigurationStoreBase + InMemoryConfigureContainer
├── Validation/            验证管线 + 跨节验证
├── ChangeDetection/       变更检测、快照、Undo/Redo
├── Events/                ConfigEventBus（继承 CNS.Core.EventBus）
├── Audit/                 审计追踪
├── Security/              访问控制、加密、配置锁定
├── Backup/                双路径备份
├── Migration/             链式版本迁移
├── Mapping/               集合映射服务
├── Secs/                  SECS/GEM 参数注册表
├── Format/                格式转换（XML/CSV/SecsBinary）
├── Sync/                  多机台同步
├── Batch/                 批量操作
└── Diagnostics/           健康诊断

CNS.Core.Configuration.Autofac/   Autofac 集成（文件配置注入 + 一站式服务注册）
CNS.Core.Configuration.Mvvm/      MVVM 绑定层
```

## 依赖关系

```
CNS.Core (零外部依赖)
  ↑
CNS.Core.Configuration (+ System.Text.Json, CompareNETObjects)
  ↑
  ├── CNS.Core.Configuration.Autofac (+ Autofac, Autofac.Configuration)
  └── CNS.Core.Configuration.Mvvm
```

## 技术栈

- .NET 8 + C# 12（双目标 `net462;net8.0`）
- System.Text.Json（序列化）
- Serilog（日志）
- CompareNETObjects（变更检测）
- CNS.Core（Result、MVVM、EventBus）

---

## 架构设计

### 设计原则

- 职责分离：IConfigure 只定义配置节，序列化/映射/验证由独立服务处理
- 指针不变：配方切换通过 IObjectMapper 属性映射，UI 绑定不失效
- 容错降级：反序列化失败不阻断整体加载，缺失属性保持默认值
- 零协议耦合：SECS/GEM 通过 Attribute + 注册表对接，不依赖 secs4net

### 层次架构

```
┌─────────────────────────────────────────────┐
│              应用层 (Demo / 业务)              │
├─────────────────────────────────────────────┤
│         Bootstrapper (初始化/关闭编排)         │
├──────────┬──────────┬───────────────────────┤
│  System  │   Base   │       Recipe          │
│ (s/k)    │ (设备级)  │  (产品级 + 配方库)      │
├──────────┴──────────┴───────────────────────┤
│           CNS.Core.Configuration           │
│  序列化 | 验证 | 变更检测 | 事件 | 安全 | 备份  │
├─────────────────────────────────────────────┤
│           CNS.Core.Configuration.Mvvm      │
│  BindableConfigureBase (UI 绑定层)            │
├─────────────────────────────────────────────┤
│              CNS.Core                      │
│  RecordResult | MVVM | EventBus | Identity   │
└─────────────────────────────────────────────┘
```

### 抽象基类体系

核心层（无 UI 依赖）：

| 基类 | 继承 | 用途 |
|------|------|------|
| `ConfigureBase` | — | 单一配置节（Key/Name/Version/IsDirty/Clone/Validate） |
| `CompositeConfigureBase<T>` | ConfigureBase | 组合容器（Children + ICompositeConfigure） |
| `ListConfigureBase<T>` | List\<T\> | 列表容器（ICompositeConfigure + IConfigure） |

标记派生：`BaseConfigureBase`、`RecipeConfigureBase`、`CompositeBaseConfigureBase<T>`、`CompositeRecipeConfigureBase<T>`

MVVM 绑定层：

| 基类 | 继承 | 额外能力 |
|------|------|----------|
| `BindableConfigureBase` | ViewModelBindableBase | SetProperty 自动标脏 + 事件发布 |
| `BindableCompositeConfigureBase<T>` | ViewModelBindableBase | ObservableCollection + ICompositeConfigure |
| `BindableListConfigureBase<T>` | List\<T\> | INotifyPropertyChanged |

### 序列化策略

`ConfigureJsonConverter` 处理 `IConfigure` 的 JSON 序列化：

- `$type`: `FullName + ", " + AssemblyShortName` — 跨 DLL 类型标识
- `$items`: `ICompositeConfigure` 的子节点数组
- `$ref`: 循环引用时写入 Guid 引用

属性过滤：排除 `[JsonIgnore]`/`[ConfigureIgnore]`/`[ConfigureItems]`/接口属性/内部状态。

容错：类型不存在→跳过，属性缺失→默认值，嵌套超限(32)→抛异常。

### 存储结构

```
Config/
├── system/           System 层 JSON 文件
├── base/             Base 层序列化文件
├── recipes/
│   ├── _index.json   配方元数据索引
│   ├── recipe_001.json
│   └── _working.json 工作区自动保存（崩溃恢复）
├── backup/           双路径备份（本地 + AppData）
└── history/          审计追踪（append-only）
```

### 初始化/关闭

`ConfigurationBootstrapper` 编排：
- 启动：检查路径 → 迁移 → 加载 System → 加载 Base → 加载 Recipe → 验证 → 恢复 _working.json
- 关闭：保存 System → 保存 Base → 保存 Recipe → 清理 _working.json → 备份

```csharp
// 通过 DI 解析（ConfigurationServiceModule 自动注册）
var bootstrapper = container.Resolve<IConfigurationBootstrapper>();

// 初始化（三级配置全部加载）
await bootstrapper.InitializeAsync();

// 按需保存（运行时手动触发）
await bootstrapper.SaveAllAsync();

// 按需加载（运行时手动触发）
await bootstrapper.LoadAllAsync();

// 关闭（三级配置全部保存 + 备份）
await bootstrapper.ShutdownAsync();
```

---

## 接口参考

### IConfigure — 配置节

```csharp
public interface IConfigure : INamed, IKeyed, IVersioned
{
    new string Name { get; set; }
    void RestoreDefault(object? param = null);
}
public interface IBaseConfigure : IConfigure { }
public interface IRecipeConfigure : IConfigure { }
```

### ICompositeConfigure — 组合配置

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

### IConfigureQuery / IConfigureContainer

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

### IConfigurationStore / IRecipeConfiguration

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

### IConfigureSerializer

```csharp
public interface IConfigureSerializer
{
    Task<RecordResult<SerializationReport>> SerializeAllAsync(string filePath, IReadOnlyList<IConfigure> sections, CancellationToken ct = default);
    Task<RecordResult<DeserializationReport>> DeserializeAllAsync(string filePath, CancellationToken ct = default);
    void RegisterType(Type type);
}
```

### 辅助服务接口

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

### Attribute 标注

| Attribute | 用途 |
|-----------|------|
| `[ParameterRange(Min, Max, Step, Unit)]` | 参数范围元数据，自动验证 |
| `[CollectionMap(Strategy, MatchKeyProperty)]` | 集合映射策略 |
| `[ConfigureIgnore]` | 序列化时排除属性 |
| `[Sensitive(MaskStyle)]` | 敏感数据标记，自动加密存储 |
| `[SecsParameter(Id, Kind, DataType)]` | SECS/GEM 参数标注 |

---

## 配方管理

### 配方切换流程

1. 反序列化目标配方 → 临时 IConfigure 集合
2. 按 Guid Key 匹配当前容器中的实例
3. IObjectMapper 属性映射（指针不变，UI 绑定不失效）
4. CollectionMapAttribute 控制集合字段映射策略
5. 发布 ConfigChangedEvent

关键约束：配方切换验证永远不阻断（防旧配方缺参数死循环），缺失参数保持默认值。

### 配方库

```csharp
public interface IRecipeLibrary
{
    IReadOnlyList<RecipeMetadata> AllRecipes { get; }
    Task<RecordResult<string>> CreateAsync(RecipeMetadata metadata, IReadOnlyList<IConfigure> sections, CancellationToken ct = default);
    Task<RecordResult> DeleteAsync(string recipeId, CancellationToken ct = default);
    Task<RecordResult> ImportAsync(string sourcePath, CancellationToken ct = default);
    Task<RecordResult> ExportAsync(string recipeId, string targetPath, CancellationToken ct = default);
}
```

### 配方存储

```
recipes/
├── _index.json          元数据索引
├── recipe_001.json      配方文件（flat 存储）
├── recipe_002.json
└── _working.json        工作区自动保存（崩溃恢复）
```

### 集合映射策略

```csharp
public enum CollectionMapStrategy
{
    None,                // 不映射
    ByIndexIfSameCount,  // 数量相同时按索引
    ByIndexOrReplace,    // 按索引，数量不同则整体替换
    ByMatchKey,          // 按 MatchKeyProperty 匹配
    ByMatchKeyWithAdd,   // 匹配 + 新增未匹配项
    Replace              // 整体替换
}
```

### 使用场景

| 场景 | 流程 |
|------|------|
| 新机部署 | Bootstrapper 初始化 → 创建默认配方 → 保存 |
| 创建配方 | 当前参数 SaveAs → 写入 recipes/ + 更新 _index.json |
| 复制配方 | 读取源 → 修改 metadata → SaveAs 新 ID |
| 删除配方 | 软删除（metadata 标记）+ 物理文件保留 N 天 |
| 导入导出 | 单文件 JSON 导入/导出 |

---

## Demo 程序

`CNS.Core.Configuration.Demo` 是一个 Avalonia 桌面应用，通过 7 个 Tab 页完整演示框架全部 15 项特性。

### 运行

```bash
dotnet run --project demo/CNS.Core.Configuration.Demo
```

### Tab 页功能

| Tab | 名称 | 演示特性 |
|-----|------|----------|
| 1 | System Config | `JsonFileOperation` section/key 读写 + 预设加载 |
| 2 | Base Config | 多设备配置 + `ValidationPipeline` + `ConfigUndoRedoService` + `ConfigSnapshotService` |
| 3 | Recipe Management | `RecipeLibrary` 创建/删除/拷贝/导入/导出/历史/过滤/恢复默认 |
| 4 | Security & Access | `ConfigAccessControl` + `ConfigLockService` + `ConfigEncryptionService` |
| 5 | Audit & Diagnostics | `FileAuditTrailService` 查询 + `ConfigDiagnostics` 健康报告/性能指标 |
| 6 | Event Bus & Batch | `ConfigEventBus` 订阅/发布 + `ConfigBatchOperations` 批量修改 |
| 7 | Format & Bootstrapper | `ConfigFormatRegistry` XML/CSV/SECS 导出 + `DualPathBackupService` + 生命周期 |

### 项目结构

```
demo/CNS.Core.Configuration.Demo/
├── Models/
│   ├── Base/           CameraConfig, MotionAxisConfig, LightControllerConfig, MotionSafetyConfig, DeviceConfigs
│   ├── Recipe/         CameraCaptureSettings, InspectionAlgorithmConfig, DefectClassificationConfig, StationRecipeConfigs
│   └── Enums/          SearchMode
├── Services/
│   ├── Modules/
│   │   └── ViewModelModule.cs   项目特定 ViewModel 注册
│   ├── AppBootstrapper.cs       Autofac 容器构建 + 初始化/关闭
│   └── ViewLocator.cs           View-ViewModel 约定定位
├── ViewModels/
│   ├── Items/          RecipeListItem, SnapshotItem, DiffItem, ValidationItem, AuditEntryItem, BackupItem, BatchModItem
│   ├── MainWindowViewModel.cs
│   ├── SystemConfigViewModel.cs
│   ├── BaseConfigViewModel.cs
│   ├── RecipeConfigViewModel.cs
│   ├── SecurityViewModel.cs
│   ├── AuditDiagnosticsViewModel.cs
│   ├── EventBusBatchViewModel.cs
│   └── FormatBootstrapperViewModel.cs
└── Views/              对应 8 个 .axaml + .axaml.cs
```
