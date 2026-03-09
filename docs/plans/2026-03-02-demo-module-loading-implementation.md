# Demo 模块化加载（移除 CNS.Mapster 直接引用）Implementation Plan

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** 让 CNS.Core.Configuration.Demo 通过配置驱动 + 运行时反射加载 `Modules` 目录中的模块 DLL，移除对 `CNS.Mapster` 的直接编译引用。

**Architecture:** 在 `CNS.Core.Configuration.Autofac` 增加通用模块加载器与配置模型，由 Demo 在 `BuildContainer()` 中调用扩展方法加载外部模块；加载优先执行 `IModuleBootstrapper`，再回退注册程序集中的 `Autofac.Module`。异常默认显式抛出，不做静默吞错。

**Tech Stack:** .NET 8/C# preview, Autofac, Microsoft.Extensions.Configuration, xUnit + FluentAssertions

---

### Task 1: 为 Autofac 集成层添加模块加载配置模型

**Files:**
- Create: `src/CNS.Core.Configuration.Autofac/Modules/ModuleLoadingOptions.cs`
- Modify: `src/CNS.Core.Configuration.Autofac/ConfigurationContainerBuilderExtensions.cs`
- Test: `tests/CNS.Core.Configuration.Autofac.Tests/ConfiguredModuleLoaderTests.cs`

**Step 1: Write the failing test**

```csharp
[Fact]
public void AddConfiguredModules_Disabled_ShouldNotThrow()
{
    var config = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Modules:Enabled"] = "false"
        })
        .Build();

    var builder = new ContainerBuilder();
    var act = () => builder.AddConfiguredModules(config);
    act.Should().NotThrow();
}
```

**Step 2: Run test to verify it fails**

Run: `dotnet test tests/CNS.Core.Configuration.Autofac.Tests/CNS.Core.Configuration.Autofac.Tests.csproj --filter AddConfiguredModules_Disabled_ShouldNotThrow`
Expected: FAIL with missing `AddConfiguredModules` / `ModuleLoadingOptions`.

**Step 3: Write minimal implementation**

```csharp
public sealed class ModuleLoadingOptions
{
    public bool Enabled { get; init; } = true;
    public bool AllowPartialLoad { get; init; }
    public List<string> SearchDirectories { get; init; } = new() { "Modules" };
    public List<string> Assemblies { get; init; } = new();
}
```

并在扩展类增加：

```csharp
public static ContainerBuilder AddConfiguredModules(this ContainerBuilder builder, IConfiguration configuration)
```

先仅完成配置绑定与 `Enabled=false` 直接返回。

**Step 4: Run test to verify it passes**

Run: `dotnet test tests/CNS.Core.Configuration.Autofac.Tests/CNS.Core.Configuration.Autofac.Tests.csproj --filter AddConfiguredModules_Disabled_ShouldNotThrow`
Expected: PASS

**Step 5: Commit**

```bash
git add src/CNS.Core.Configuration.Autofac/Modules/ModuleLoadingOptions.cs src/CNS.Core.Configuration.Autofac/ConfigurationContainerBuilderExtensions.cs tests/CNS.Core.Configuration.Autofac.Tests/ConfiguredModuleLoaderTests.cs
git commit -m "feat: add module loading options and extension entry"
```

### Task 2: 实现配置驱动模块加载器（IModuleBootstrapper + Autofac.Module）

**Files:**
- Create: `src/CNS.Core.Configuration.Autofac/Modules/IModuleBootstrapper.cs`
- Create: `src/CNS.Core.Configuration.Autofac/Modules/ConfiguredModuleLoader.cs`
- Modify: `src/CNS.Core.Configuration.Autofac/ConfigurationContainerBuilderExtensions.cs`
- Test: `tests/CNS.Core.Configuration.Autofac.Tests/ConfiguredModuleLoaderTests.cs`

**Step 1: Write the failing test**

```csharp
[Fact]
public void AddConfiguredModules_MissingAssembly_ShouldThrow()
{
    var config = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Modules:Enabled"] = "true",
            ["Modules:SearchDirectories:0"] = "Modules",
            ["Modules:Assemblies:0"] = "NotExists.Module.dll",
            ["Modules:AllowPartialLoad"] = "false"
        })
        .Build();

    var builder = new ContainerBuilder();
    var act = () => builder.AddConfiguredModules(config);
    act.Should().Throw<InvalidOperationException>();
}
```

**Step 2: Run test to verify it fails**

Run: `dotnet test tests/CNS.Core.Configuration.Autofac.Tests/CNS.Core.Configuration.Autofac.Tests.csproj --filter AddConfiguredModules_MissingAssembly_ShouldThrow`
Expected: FAIL because loader logic not implemented.

**Step 3: Write minimal implementation**

实现加载器核心：

```csharp
public interface IModuleBootstrapper
{
    void Configure(ContainerBuilder builder);
}
```

```csharp
// 1) Resolve file path by SearchDirectories + Assemblies
// 2) Assembly.LoadFrom
// 3) Instantiate IModuleBootstrapper and invoke Configure
// 4) Instantiate Autofac.Module and RegisterModule
// 5) Respect AllowPartialLoad
```

**Step 4: Run test to verify it passes**

Run: `dotnet test tests/CNS.Core.Configuration.Autofac.Tests/CNS.Core.Configuration.Autofac.Tests.csproj --filter AddConfiguredModules_MissingAssembly_ShouldThrow`
Expected: PASS

**Step 5: Commit**

```bash
git add src/CNS.Core.Configuration.Autofac/Modules/IModuleBootstrapper.cs src/CNS.Core.Configuration.Autofac/Modules/ConfiguredModuleLoader.cs src/CNS.Core.Configuration.Autofac/ConfigurationContainerBuilderExtensions.cs tests/CNS.Core.Configuration.Autofac.Tests/ConfiguredModuleLoaderTests.cs
git commit -m "feat: add configured module loader for external dll modules"
```

### Task 3: Demo 启动改为配置驱动模块加载

**Files:**
- Modify: `demo/CNS.Core.Configuration.Demo/Services/AppBootstrapper.cs`
- Modify: `demo/CNS.Core.Configuration.Demo/Config/appsettings.json`

**Step 1: Write the failing test**

用现有 Demo 手工冒烟作为失败验证（该项目暂无自动化测试项目）：

```text
预期变更前：必须编译引用 CNS.Mapster 才能调用 AddMapsterMapping()
目标变更后：移除 using CNS.Mapster 后仍可编译，并通过 Modules 配置加载 Mapster 模块
```

**Step 2: Run check to verify it fails (before implementation)**

Run: `dotnet build demo/CNS.Core.Configuration.Demo/CNS.Core.Configuration.Demo.csproj`
Expected: 在移除 `using CNS.Mapster` 与 `AddMapsterMapping` 后会编译失败（尚未接入新扩展前）。

**Step 3: Write minimal implementation**

`AppBootstrapper.BuildContainer()` 变更为：

```csharp
containerBuilder.AddConfigurationModule(appConfig, devicesPath);
containerBuilder.AddConfiguredModules(appConfig);
containerBuilder.RegisterModule<ViewModelModule>();
```

`appsettings.json` 增加：

```json
"Modules": {
  "Enabled": true,
  "AllowPartialLoad": false,
  "SearchDirectories": [ "Modules" ],
  "Assemblies": [ "CNS.Mapster.dll" ]
}
```

**Step 4: Run build to verify it passes**

Run: `dotnet build demo/CNS.Core.Configuration.Demo/CNS.Core.Configuration.Demo.csproj`
Expected: PASS

**Step 5: Commit**

```bash
git add demo/CNS.Core.Configuration.Demo/Services/AppBootstrapper.cs demo/CNS.Core.Configuration.Demo/Config/appsettings.json
git commit -m "refactor: load mapster via configured external module"
```

### Task 4: 移除 Demo 对 CNS.Mapster 直接编译引用并保留复制规则

**Files:**
- Modify: `demo/CNS.Core.Configuration.Demo/CNS.Core.Configuration.Demo.csproj`

**Step 1: Write the failing check**

```text
预期目标：csproj 不再出现可参与编译引用的 CNS.Mapster ProjectReference。
```

**Step 2: Run check to verify current state fails goal**

Run: `rg "CNS\.Mapster\.csproj" demo/CNS.Core.Configuration.Demo/CNS.Core.Configuration.Demo.csproj -n`
Expected: 命中至少 1 处直接引用。

**Step 3: Write minimal implementation**

- 删除可参与编译的 `ProjectReference Include="...CNS.Mapster.csproj"`。
- 保留（或调整）仅用于构建复制的输入项与 `CopyLibrariesToOutput` 目标。

**Step 4: Run check to verify it passes**

Run: `rg "ProjectReference Include=.*CNS\.Mapster\.csproj\"\\s*/>" demo/CNS.Core.Configuration.Demo/CNS.Core.Configuration.Demo.csproj -n`
Expected: 无直接编译引用，仅保留复制用途的声明。

**Step 5: Commit**

```bash
git add demo/CNS.Core.Configuration.Demo/CNS.Core.Configuration.Demo.csproj
git commit -m "build: remove direct mapster project reference from demo"
```

### Task 5: 全量验证与文档同步

**Files:**
- Modify: `CHANGELOG.md`（仅补充本次行为变更）

**Step 1: Write failing verification target**

```text
必须验证：Autofac.Tests 通过 + Demo 构建通过 + 运行时模块配置可读取。
```

**Step 2: Run verification (baseline + after changes)**

Run:

```bash
dotnet test tests/CNS.Core.Configuration.Autofac.Tests/CNS.Core.Configuration.Autofac.Tests.csproj
dotnet build demo/CNS.Core.Configuration.Demo/CNS.Core.Configuration.Demo.csproj
```

Expected: 全部 PASS。

**Step 3: Write minimal docs update**

在 `CHANGELOG.md` 增加：
- Demo 不再直接引用 CNS.Mapster
- 新增配置驱动模块加载（IModuleBootstrapper + Autofac.Module）

**Step 4: Re-run verification**

Run:

```bash
dotnet test tests/CNS.Core.Configuration.Autofac.Tests/CNS.Core.Configuration.Autofac.Tests.csproj
dotnet build demo/CNS.Core.Configuration.Demo/CNS.Core.Configuration.Demo.csproj
```

Expected: 全部 PASS。

**Step 5: Commit**

```bash
git add CHANGELOG.md
git commit -m "docs: record demo external module loading change"
```

