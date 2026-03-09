# CNS.Core.Configuration 架构设计

## 三级配置体系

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

## 设计原则

- 职责分离：IConfigure 只定义配置节，序列化/映射/验证由独立服务处理
- 指针不变：配方切换通过 IObjectMapper 属性映射，UI 绑定不失效
- 容错降级：反序列化失败不阻断整体加载，缺失属性保持默认值
- 零协议耦合：SECS/GEM 通过 Attribute + 注册表对接，不依赖 secs4net

## 配置层级

| 层级 | 说明 | 存储方式 | 切换 |
|------|------|----------|------|
| System | 软件平台级，section/key 模式 | `JsonFileOperation` | 不切换 |
| Base | 设备级，`IConfigure` 集合容器 | `BaseConfiguration` | 不随产品切换 |
| Recipe | 产品级，`IConfigure` 集合容器 | `RecipeConfiguration` | 按产品/批次切换 |

## 抽象基类体系

核心层（无 UI 依赖）：

| 基类 | 用途 |
|------|------|
| `ConfigureBase` | 单一配置节（Key/Name/Version/IsDirty/Clone/Validate） |
| `CompositeConfigureBase<T>` | 组合容器（Children + ICompositeConfigure） |
| `ListConfigureBase<T>` | 列表容器（ICompositeConfigure + IConfigure） |

MVVM 绑定层：

| 基类 | 额外能力 |
|------|----------|
| `BindableConfigureBase` | SetProperty 自动标脏 + 事件发布 |
| `BindableCompositeConfigureBase<T>` | ObservableCollection + ICompositeConfigure |
| `BindableListConfigureBase<T>` | INotifyPropertyChanged |

## 序列化策略

`ConfigureJsonConverter` 处理 `IConfigure` 的 JSON 序列化：

- `$type`: 跨 DLL 类型标识
- `$items`: ICompositeConfigure 的子节点数组
- `$ref`: 循环引用时写入 Guid 引用

## 存储结构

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

## 初始化/关闭编排

`ConfigurationBootstrapper` 实现 `IConfigurationBootstrapper`，编排三级配置的完整生命周期：

```
InitializeAsync:
  1. EnsureDirectories（system/base/recipes/backup/history）
  2. Migrate（Base + Recipe 文件迁移）
  3. System.LoadAsync（section/key 模式）
  4. Base.LoadAsync（设备级 IConfigure 集合）
  5. Recipe.LoadAsync（产品级 IConfigure 集合）
  6. ValidationPipeline.ValidateAll（Critical → 中止）
  7. TryRecoverWorkingFile（崩溃恢复）

ShutdownAsync:
  1. System.SaveAsync
  2. Base.SaveAsync
  3. Recipe.SaveAsync
  4. 清理 _working.json
  5. BackupService.BackupAsync（Base + Recipe）

SaveAllAsync（按需保存）:
  1. System.SaveAsync
  2. Base.SaveAsync
  3. Recipe.SaveAsync
  4. BackupService.BackupAsync（Base + Recipe）

LoadAllAsync（按需加载）:
  1. System.LoadAsync
  2. Base.LoadAsync
  3. Recipe.LoadAsync
```

### DI 注册

`ConfigurationServiceModule` 自动注册：
- `IBaseConfiguration` → `BaseConfiguration`（单例，basePath/base.json）
- `IRecipeConfiguration` → `RecipeConfiguration`（单例，recipePath/default.json）
- `ISettingsFileOperation` → `JsonFileOperation`（单例，systemPath/system.json）
- `IConfigurationBootstrapper` → `ConfigurationBootstrapper`（单例，可通过 `EnableBootstrapper = false` 关闭）

## 依赖关系

```
CNS.Core (零外部依赖)
  ↑
CNS.Core.Configuration (+ System.Text.Json, CompareNETObjects)
  ↑
  ├── CNS.Core.Configuration.Autofac (+ Autofac, Autofac.Configuration)
  │     FileInjectionModule — 通用 JSON 文件注入
  │     ConfigurationServiceModule — 一站式核心服务注册
  │     ConfigureContainerPopulator — IConfigure → IConfigureContainer 自动填充
  │     ConfigurationContainerBuilderExtensions — Fluent API
  └── CNS.Core.Configuration.Mvvm (UI 绑定层，独立项目)
```
