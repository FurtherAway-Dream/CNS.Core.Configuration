# Changelog

All notable changes to this project will be documented in this file.

## [Unreleased]

### Fixed
- **影响范围**: ConfigurationBootstrapper + Demo 配置树显示
- `ConfigurationBootstrapper.InitializeAsync()` 新增步骤 4: 在加载 Base/Recipe 之前调用 `SyncStoresFromContainer()`，确保 DI 注册的配置节先进入 Store，修复初始化后 Sections 为空的问题

### Changed
- **影响范围**: Demo BaseConfigViewModel / RecipeConfigViewModel
- 配置对象树数据源从 `IBaseConfiguration.Sections` / `IRecipeConfiguration.Sections` 改为 `IConfigureContainer.Sections` 按 `IBaseConfigure` / `IRecipeConfigure` 标记接口过滤，避免依赖同步机制

### Added
- **影响范围**: Demo RecipeConfigView 配方管理完善
- RecipeConfigView 新增完整配方操作 UI：创建配方表单（名称/描述/版本/分类）、删除/拷贝/导出/导入/重命名按钮
- 新增 `ImportRecipeCommand`：从 `import/` 目录批量导入配方 JSON 文件
- 新增 `RenameRecipeCommand`：通过 `RecipeLibrary.UpdateMetadataAsync` 重命名配方
- 新增 `ViewHistoryCommand` + `HistoryEntries` + `HistoryItem`：集成 `FileAuditTrailService` 查询配方参数修改历史
- 配方操作（创建/删除/拷贝）自动记录审计条目
- 配方列表 ItemTemplate 增加分类标签显示
- 参数修改历史面板（时间/操作/配方/用户/详情列）
- **影响范围**: Demo BaseConfigView 功能完善
- BaseConfigView 工具栏新增"捕获快照"、"对比快照"、"验证"按钮
- 新增快照与差异展示面板（Expander 折叠区域）
- 新增验证结果展示面板（Expander 折叠区域）

## [Unreleased]

### Changed
- **影响范围**: Mapster 映射模块（项目重命名 + 跨解决方案移动）
- 重命名 `CNS.Core.Configuration.Mapster` → `CNS.Mapster`（通用映射库，不绑定 Configuration 领域）
- 跨解决方案移动：从 `Configuration/` 解决方案移至 `Core/` 解决方案
- 重组 Mapster 项目结构：`MapsterMappingModule.cs` 移入 `Modules/` 文件夹
- `Registers/` 目录移入 `Modules/Registers/`，统一模块组织规范
- 命名空间更新：`CNS.Core.Configuration.Mapster` → `CNS.Mapster`，`CNS.Core.Configuration.Mapster.Registers` → `CNS.Mapster.Modules.Registers`

### Added
- **影响范围**: Demo 项目集成
- Demo 项目添加 `CNS.Mapster` 跨解决方案项目引用
- Demo 项目配置 `OutputPath=..\..\Build\`
- Demo 项目添加 MSBuild Copy Target 自动收集 DLL 到 `Build\Modules\`（包含跨解决方案依赖）
- `AppBootstrapper.cs` 注册 Mapster 映射模块（`containerBuilder.AddMapsterMapping()`）

### Changed
- **影响范围**: Demo 模块加载
- Demo `AppBootstrapper` 改为 `containerBuilder.AddConfiguredModules(appConfig)`，通过配置驱动加载外部模块
- 新增 `Modules` 配置节（`Enabled` / `AllowPartialLoad` / `SearchDirectories` / `Assemblies`）
- Demo 项目移除对 `CNS.Mapster` 的直接编译引用，仅保留构建复制到 `Modules\` 并运行时加载
- Demo 项目增加 `Mapster` NuGet 依赖，确保外部 `CNS.Mapster.dll` 运行时可解析其依赖程序集
- 外部 `Autofac.Module` 加载支持“无无参构造”场景：可自动创建默认构造参数实例（含 options 类型）
- `ConfigurationBootstrapper` 在 `ShutdownAsync/SaveAllAsync` 前先将 `IConfigureContainer` 中的 `IBaseConfigure` / `IRecipeConfigure` 同步到对应 Store，修复关闭软件后基础配置未自动保存的问题
- Base/Recipe 配置界面统一为 TreeView + 属性表格交互，按对象树编辑，不再依赖手工字段面板
- Base 树源改为 `IBaseConfiguration.Sections`，Recipe 树源改为 `IRecipeConfiguration.Sections`
- Recipe 列表选择后调用 `IRecipeConfiguration.SwitchAsync`，切换后刷新树与属性面板

### Added
- **影响范围**: 配置对象树与回归测试
- 新增 `ConfigureTreeNode` / `ConfigureTreeBuilder` 用于构建 `IConfigure` 对象树
- 新增 `ReflectionPropertyGridBuilder` + `PropertyGridItem` 以通用反射方式编辑选中对象属性
- 新增 `ConfigureTreeBuilderTests` 与 `PointerStabilityTests`，覆盖对象树构建及 Base/Recipe 指针不变语义

### Added
- **影响范围**: CNS.Core.Configuration.Autofac
- 新增 `ModuleLoadingOptions`、`IModuleBootstrapper`、`ConfiguredModuleLoader`
- 新增 `AddConfiguredModules(IConfiguration)` 扩展方法，支持先执行 `IModuleBootstrapper` 再注册 `Autofac.Module`

### Documentation
- **影响范围**: CLAUDE.md 和 build-output-config Skill 约束完善
- CLAUDE.md 新增第 6.2.1 节：模块项目组织规范（强制使用 `Modules/` 文件夹）
- CLAUDE.md 新增第 6.2.2 节：集成模块命名规范（领域特定 vs 通用集成）
- CLAUDE.md 强化第 6.2 节：Demo 项目强制配置 OutputPath 和 MSBuild Copy Target
- build-output-config Skill 新增 "Demo 项目模板" 章节，包含：
  - Demo 项目 .csproj 完整模板
  - 跨解决方案引用配置示例
  - Demo 项目与生产 EXE 的区别对比表
  - 配置文件复制策略

### Fixed
- **影响范围**: CNS.Core.Configuration.Autofac
- 修复 `ConfigurationServiceModule.RegisterEncryption()` 默认密钥长度错误（66 字符 → 64 字符）
- 修复 Demo `appsettings.json` 中 `Encryption:KeyHex` 长度错误（66 字符 → 64 字符）

### Added (历史记录)
- **影响范围**: Mapping 模块（新项目 CNS.Core.Configuration.Mapster）
- 提取 Mapster 映射为独立项目 `CNS.Core.Configuration.Mapster`，与 `CNS.Core.Configuration.Autofac` 解耦
- 新增 `ConfigurePropertyFilterRegister` — 统一属性过滤（6 种忽略规则合一）
  - `[ConfigureIgnore]` — IsDirty, IsValid, ItemType, ChildCount 等
  - `[JsonIgnore]` — 与 PropertyCache / ConfigureCloner 对齐
  - `[ConfigureItems]` — Children 集合
  - `[Browsable(false)]` — Key 等 UI 隐藏属性
  - PropertyCache 硬编码排除名 — Capacity, Count 等来自 List&lt;T&gt;
  - 无 setter 只读属性 — IsValid 等计算属性
- 新增 `ConfigureBaseNestedRegister` — 嵌套 ConfigureBase 属性调用 Clone() 深拷贝
- 新增 `SensitivePropertyRegister` — [Sensitive] 属性忽略（默认关闭，作为扩展点）
- `MapsterMappingOptions` 扩展 7 个新开关（全部默认启用，IgnoreSensitiveProperties 默认关闭）
- 新增 `MapsterContainerBuilderExtensions.AddMapsterMapping()` 扩展方法
- ~34 个新增/迁移测试

### Changed
- **影响范围**: CNS.Core.Configuration.Autofac
- 从 Autofac 项目移除 Mapping 目录（MapsterObjectMapper, ConfigureIgnoreRegister, MapsterMappingModule, MapsterMappingOptions）
- 从 Autofac 项目移除 Mapster NuGet 依赖
- 从 `ConfigurationContainerBuilderExtensions` 移除 `AddMapsterMapping()` 方法

### Added
- **影响范围**: Mapping 模块（CNS.Core.Configuration.Autofac）
- 新增 `MapsterMappingModule` — 基于 Mapster 的 `IObjectMapper` Autofac 注册模块
- 新增 `MapsterObjectMapper` — 实例级 `TypeAdapterConfig`，支持 `Compile()` 编译优化
  - `ShallowCopyForSameType(false)` 强制同类型深映射
  - `PreserveReference(true)` + `MaxDepth(8)` 防循环引用
  - `ICompositeConfigure` 类型拒绝映射，引导使用 `ConfigureCloner`
- 新增 `ConfigureIgnoreRegister` — 自动扫描 `[ConfigureIgnore]` 属性并注册 Mapster 忽略规则
- 新增 `MapsterMappingOptions` — 映射选项（自动忽略、程序集扫描、自定义 IRegister、编译开关）
- 新增 `AddMapsterMapping()` 扩展方法（独立于 `AddConfigurationModule`，Mapster 为可选依赖）
- Mapster 版本按目标框架分离：net462 使用 7.3.0（netstandard2.0），net8.0 使用 7.4.0
- 14 个新增 Mapster 映射单元测试

### Added
- **影响范围**: FileInjectionModule / properties 节
- `properties` 节支持 `dependency` 属性注入 — Unity 风格 `{ "dependency": { "type": "...", "key": "..." } }` 语法
  - `type`（可选）— 解析的服务类型，省略时默认使用属性声明类型
  - `key`（可选）— keyed 解析，省略时按 type 无键解析
  - dependency 目标可在任意 JSON 文件中注册（所有文件共享同一 ContainerBuilder）
- `Load()` 路由从两路变三路：`HasConstructorSection` → `HasPropertyDependencies` → 标准委托
- `RegisterWithConstructor` 增强：`Bind` 后追加 `ApplyPropertyDependencies` 调用，constructor + property dependency 可同时生效
- 5 个新增 property dependency 单元测试

### Changed
- **影响范围**: Demo 设备配置（cameras / lights / motion / decoders / plc）
- 新增 `communications.json` — 10 个 `CommunicationConfig` 独立注册为 keyed 组件，集中管理所有设备通讯参数
- `cameras.json` 3 个相机的 `Communication` 属性改为 `dependency` 引用（`TopCameraComm` / `BottomCameraComm` / `SideCameraComm`）
- `light-top/bottom/side.json` 3 个光源控制器的 `Communication` 属性改为 `dependency` 引用（`TopLightComm` / `BottomLightComm` / `SideLightComm`）
- `motion-controller.json` 运动控制器的 `Communication` 属性改为 `dependency` 引用（`MotionCtrlComm`）
- `decoders.json` 2 个解码器的 `Communication` 属性改为 `dependency` 引用（`LinearDecoderComm` / `RotaryDecoderComm`）
- `plc.json` PLC 的 `Communication` 属性改为 `dependency` 引用（`MainPlcComm`）

### Added
- **影响范围**: ConfigureBase / ListConfigureBase / MVVM 基类
- 新增 `InvalidateKey()` 受保护方法 — 重置 `_key` 缓存，下次访问 `Key` 时重新调用 `CreateKeyIdentity()`
  - 同步添加到 `ConfigureBase`、`ListConfigureBase<T>`、`BindableConfigureBase`、`BindableCompositeConfigureBase<T>`、`BindableListConfigureBase<T>`
  - Demo `LightSourceChannel.ChannelIndex` setter 调用 `InvalidateKey()`
  - Demo `MotionAxisConfig.AxisIndex` setter 调用 `InvalidateKey()`
  - `TestIndexedConfigure.Index` 改为带 backing field + `InvalidateKey()` 调用
  - 新增 `Key_ShouldUpdate_WhenKeyIdentityPropertyChanges` 测试

### Changed
- **影响范围**: ConfigureBase / ListConfigureBase / MVVM 基类 / Demo 模型
- `ConfigureBase.Key` 生成逻辑改为调用 `CreateKeyIdentity()` 虚方法，支持子类自定义 Key 标识
  - 同步修改 `ListConfigureBase<T>`、`BindableConfigureBase`、`BindableCompositeConfigureBase<T>`、`BindableListConfigureBase<T>`
  - 默认行为不变（`GetType().FullName`），向后兼容
- Demo `LightSourceChannel` 重写 `CreateKeyIdentity` 为 `{FullName}_{ChannelIndex}`，同类型不同通道 Key 唯一
- Demo `MotionAxisConfig` 重写 `CreateKeyIdentity` 为 `{FullName}_{AxisIndex}`，同类型不同轴 Key 唯一
- 新增 `TestIndexedConfigure` 测试辅助类及 3 个 Key 唯一性测试

### Changed
- **影响范围**: FileInjectionModule / Demo 光源配置
- `array` 分支新增 `dependency` 引用支持 — Unity 风格 `<array><dependency name="xxx" /></array>` 模式
  - array 子项可以是 `{ "dependency": { "key": "xxx", "type": "..." } }` 形式，从容器按 key 解析
  - 含 dependency 项时整个 array 变为延迟工厂（`CreateDeferredArray`），支持混合内联对象与引用
- `dependency` 分支简化为单实例解析（`ResolveKeyed` / `Resolve`），移除 `ResolveKeyedFactory` 方法
- `light-top.json` 4 个通道改为独立 key（`TopCh0` ~ `TopCh3`），controller 通过 `array` + `dependency` 逐个引用
- 删除 `Constructor_DependencyKeyedCollection_ShouldResolveMatchingItems` 测试及 `TestParentWithKeyedCollection` 辅助类
- 新增 `Constructor_ArrayWithDependency_ShouldResolveNamedItems` 测试

### Added
- **影响范围**: FileInjectionModule / Demo 光源配置
- `FileInjectionModule` 支持 `dependency` + `key` 解析集合参数 — 当构造函数参数为集合类型（`IEnumerable<T>` 等）时，自动提取元素类型 T 并调用 `ResolveKeyed(key, typeof(IEnumerable<T>))` 获取所有同 key 注册实例
- 新增 `ResolveKeyedFactory` 私有方法，统一 keyed 单实例/集合解析逻辑
- 新增测试 `Constructor_DependencyKeyedCollection_ShouldResolveMatchingItems`

### Changed
- **影响范围**: Demo 光源配置（light-top.json）
- `light-top.json` 从 `constructor.array` 内联模式迁移到通道独立注册 + `dependency` + `key` 引用模式
  - 4 个 `LightSourceChannel` 拆为独立 `components`，各自注册为 `Keyed<LightSourceChannel>("TopLight")`
  - `LightControllerConfig` 的 `constructor` 改用 `dependency` + `key: "TopLight"` 从容器解析通道集合

### Added
- `FileInjectionModule` 支持 `constructor` 节 — Unity 风格构造函数参数显式注入
  - `array` 参数：内联实例集合（替代旧 `injectChildren`）
  - `value` 参数：标量值或内联单对象
  - `dependency` 参数：容器 Resolve（可选 keyed 解析）
  - 未声明参数自动由容器隐式 Resolve
  - 贪心构造函数匹配算法（参数名 OrdinalIgnoreCase）
- 8 个新增 `constructor` 节单元测试（array / value / dependency / 混合 / 错误路径）

### Changed
- Light JSON 配置从 `injectChildren` 迁移到 `constructor` 格式（light-top / light-bottom / light-side）
- `FileInjectionModule` 内部重构：移除 `HasInjectChildren` / `RegisterWithChildInjection` / `FindCollectionConstructor` 等旧方法，新增 `HasConstructorSection` / `RegisterWithConstructor` / `FindBestConstructor` / `ResolveParamValue` 等
- 无 `constructor` 节的组件委托给 `ConfigurationModule` 处理（`DelegateToConfigurationModule`）

### Fixed
- `DelegateToConfigurationModule` 中 `AsEnumerable()` key 路径剥离逻辑修正（使用 `section.Path` 精确前缀）

### Added
- `IConfigurationBootstrapper.SaveAllAsync()` — 按需保存所有配置（System + Base + Recipe + 备份）
- `IConfigurationBootstrapper.LoadAllAsync()` — 按需加载所有配置（System + Base + Recipe）
- `ConfigurationBootstrapper` 支持 System 层（`ISettingsFileOperation`）集中初始化/关闭
- `ConfigurationServiceModule` 自动注册 `IBaseConfiguration`、`IRecipeConfiguration`、`IConfigurationBootstrapper`
- `ConfigurationServiceOptions.EnableBootstrapper` — 引导器开关（默认启用）
- `DualPathBackupService` / `ValidationPipeline` 同时注册接口（`IBackupService` / `IValidationPipeline`）
- `JsonFileOperation` 同时注册 `ISettingsFileOperation` 接口
- 8 个新增 Bootstrapper 注册测试

### Changed
- `DeviceConfigurationModule` → `FileInjectionModule`（通用化，去除设备概念）
- `DeviceConfigurationOptions` → `FileInjectionOptions`
- `AddDeviceConfiguration()` → `AddFileInjection()`
- 参数名 `devicesPath` → `configPath`

### Added
- `CNS.Core.Configuration.Autofac` — Autofac 集成项目（双目标 net462;net8.0）
  - `FileInjectionModule` — 通用 JSON 文件注入（多目录、递归、自定义模式）
  - `ConfigurationServiceModule` — 一站式核心服务注册（12 项服务按需开关）
  - `ConfigureContainerPopulator` — IConfigure → IConfigureContainer 自动填充（IStartable）
  - `ConfigurationContainerBuilderExtensions` — Fluent API（AddConfigurationModule 一行搞定）
- `InMemoryConfigureContainer` — 纯内存线程安全配置容器（主库 Store 命名空间）
- 12 个新增单元测试（Autofac 集成测试项目）

### Changed
- Renamed project from Chase.Core.Configuration to CNS.Core.Configuration
- Merged Base, Recipe, System, Bootstrapper sub-projects into core CNS.Core.Configuration
  - Eliminated 4 redundant .csproj files and simplified solution structure
  - Renamed System namespace to SystemConfig to avoid BCL namespace conflict
  - CNS.Core.Configuration.Mvvm remains independent (UI concern separation)
- Demo AppBootstrapper 简化：BuildContainer 从 ~15 行缩减到 ~5 行
- Demo AppBootstrapper.Initialize() → InitializeAsync()，委托 IConfigurationBootstrapper 三级初始化
- Demo AppBootstrapper.ShutdownAsync() 简化为委托 IConfigurationBootstrapper.ShutdownAsync()
- Demo 移除 DemoConfigureContainer/DemoConfigureContainerPopulator/DeviceModule/ServiceModule
- Demo 改用 IConfigureContainer 接口（不再依赖具体类型）

### Fixed
- Added XML documentation comments to all test project public members (CS1591)
- Fixed empty catch block in Demo BaseConfigViewModel.UpdateJsonPreview
- Replaced .Wait() calls with async/await in RecipeLibraryTests
- Replaced .GetAwaiter().GetResult() with async/await in ChainConfigMigratorTests
- Added comments for magic numbers in ConfigDiagnostics and ConfigureJsonConverter

## [1.0.0] - 2026-02-26

### Added
- Three-tier configuration system (System / Base / Recipe)
- ConfigureBase, CompositeConfigureBase<T>, ListConfigureBase<T> base classes
- MVVM binding layer (BindableConfigureBase, BindableCompositeConfigureBase<T>)
- JSON serialization with $type polymorphism, $items, $ref cycle detection
- Validation pipeline with ParameterRange attribute auto-validation
- Change detection with CompareNETObjects
- Undo/Redo service (command pattern)
- Config event bus
- Access control (Operator/Engineer/Admin roles)
- AES-256 encryption for sensitive data
- Configuration locking service
- Dual-path backup service
- Chain migration for version upgrades
- Recipe library (CRUD + import/export)
- SECS/GEM parameter registry
- Format converters (XML/CSV/SecsBinary)
- Config diagnostics and health reporting
- Bootstrapper for initialization/shutdown orchestration
- Avalonia Demo application with Semi.Avalonia theme
