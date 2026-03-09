# CNS.Core.Configuration.Demo 模块化加载设计（CNS.Mapster）

## 背景与目标

当前 Demo 通过 `ProjectReference + using CNS.Mapster` 直接编译依赖模块库，和“模块注入/运行时发现”目标不一致。  
目标是让 `CNS.Mapster` 以外部模块方式加载：Demo 不再直接引用模块项目，仅通过配置和目录扫描在运行时完成注册。

## 约束与范围

- 采用**可配置扫描目录**，默认 `Modules`。
- 同时支持两类模块入口，优先级固定：
  1. `IModuleBootstrapper`
  2. `Autofac.Module`
- 构建产物继续用现有 `.csproj` 拷贝规则将模块 DLL 复制到 `$(TargetDir)Modules`。
- 失败默认显式抛错（不静默降级），可通过配置项控制是否允许部分加载。

## 方案对比结论

选型为 **C 方案：纯配置驱动模块声明加载**。  
理由：最符合“Demo 与具体模块解耦”的目标，可扩展到后续模块，不依赖硬编码程序集名或编译引用。

## 设计

### 1) 配置模型

在 `Config/appsettings.json` 增加 `Modules` 节，例如：

```json
{
  "Modules": {
    "Enabled": true,
    "AllowPartialLoad": false,
    "SearchDirectories": [ "Modules" ],
    "Assemblies": [ "CNS.Mapster.dll" ]
  }
}
```

对应选项类：

- `ModuleLoadingOptions`
  - `Enabled`
  - `AllowPartialLoad`
  - `SearchDirectories`
  - `Assemblies`

### 2) 运行时加载器

新增 `ConfiguredModuleLoader`，职责：

1. 解析并规范化目录（相对路径基于 `AppDomain.CurrentDomain.BaseDirectory`）。
2. 根据 `Assemblies` 白名单定位目标 DLL。
3. 加载程序集并发现类型。
4. 先执行 `IModuleBootstrapper.Configure(ContainerBuilder)`。
5. 再注册 `Autofac.Module`（`builder.RegisterModule(...)`）。

### 3) 启动流程调整

`AppBootstrapper.BuildContainer()` 流程：

1. 读取 `Config/appsettings.json`
2. `AddConfigurationModule(appConfig, devicesPath)`
3. `ConfiguredModuleLoader.LoadAndRegister(containerBuilder, moduleOptions)`
4. `RegisterModule<ViewModelModule>()`
5. `Build()`

并移除 Demo 对 `CNS.Mapster` 的直接 using 与显式扩展方法调用。

## 错误处理策略

- 默认 `AllowPartialLoad=false`：以下任一情况抛 `InvalidOperationException` 并终止启动
  - 配置声明 DLL 不存在
  - 程序集加载失败
  - 模块实例化失败
  - 模块注册失败
- 异常消息需包含：模块文件名、扫描目录、失败阶段（发现/加载/注册）。

## 测试策略

1. **单元测试**
   - `ModuleLoadingOptions` 绑定与默认值
   - 目录归一化与白名单过滤
2. **集成测试**
   - 在测试输出目录放入模块 DLL，构建容器后验证 Mapster 相关服务可解析
3. **负例测试**
   - 声明不存在 DLL，断言启动抛出预期异常

## 验收标准

- Demo 项目不再包含 `CNS.Mapster` 直接 `ProjectReference`。
- Demo 运行时可从配置目录成功加载 `CNS.Mapster.dll` 并完成注册。
- 缺失/错误模块配置时行为与 `AllowPartialLoad` 一致。
