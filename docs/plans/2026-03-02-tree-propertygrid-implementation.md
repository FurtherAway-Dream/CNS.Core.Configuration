# Base/Recipe TreeView + PropertyGrid Implementation Plan

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** 将 Base 与 Recipe 两个页面统一改造成 TreeView + PropertyGrid 交互，并保持加载/切换时对象引用不变、仅属性值更新。

**Architecture:** 左侧树由 `IBaseConfiguration` / `IRecipeConfiguration` 的配置对象构建，右侧 PropertyGrid 直接绑定选中节点对象实例。加载与切换继续复用 `ConfigurationStoreBase.LoadAsync` / `RecipeConfiguration.SwitchAsync` 的映射策略，UI 只刷新显示与属性，不替换绑定对象引用。

**Tech Stack:** Avalonia, ReactiveUI, Autofac, CNS.Core.Configuration (ConfigureCloner / IObjectMapper), xUnit + FluentAssertions

---

### Task 1: 引入 PropertyGrid 依赖并建立最小可用页面骨架

**Files:**
- Modify: `demo/CNS.Core.Configuration.Demo/CNS.Core.Configuration.Demo.csproj`
- Modify: `demo/CNS.Core.Configuration.Demo/Views/BaseConfigView.axaml`
- Modify: `demo/CNS.Core.Configuration.Demo/Views/RecipeConfigView.axaml`

**Step 1: Write the failing check**

```text
Base/Recipe 视图中引用 PropertyGrid 控件时当前项目无法编译（缺少包）。
```

**Step 2: Run check to verify it fails**

Run: `dotnet build demo\CNS.Core.Configuration.Demo\CNS.Core.Configuration.Demo.csproj --nologo`
Expected: FAIL with missing PropertyGrid control type/namespace.

**Step 3: Write minimal implementation**

- 在 Demo 项目添加 Avalonia 可用的 PropertyGrid NuGet（选型以可用控件为准）。
- Base/Recipe 视图先改成二栏布局：左 TreeView，右 PropertyGrid（先可渲染占位绑定）。

**Step 4: Run check to verify it passes**

Run: `dotnet build demo\CNS.Core.Configuration.Demo\CNS.Core.Configuration.Demo.csproj --nologo`
Expected: PASS

**Step 5: Commit**

```bash
git add demo/CNS.Core.Configuration.Demo/CNS.Core.Configuration.Demo.csproj demo/CNS.Core.Configuration.Demo/Views/BaseConfigView.axaml demo/CNS.Core.Configuration.Demo/Views/RecipeConfigView.axaml
git commit -m "feat: scaffold treeview and propertygrid layout for base and recipe"
```

### Task 2: 建立通用树节点模型与树构建服务

**Files:**
- Create: `demo/CNS.Core.Configuration.Demo/ViewModels/Items/ConfigTreeNode.cs`
- Create: `demo/CNS.Core.Configuration.Demo/Services/ConfigTreeBuilder.cs`
- Modify: `demo/CNS.Core.Configuration.Demo/Services/Modules/ViewModelModule.cs`
- Test: `tests/CNS.Core.Configuration.Tests/Tree/ConfigTreeBuilderTests.cs`

**Step 1: Write the failing test**

```csharp
[Fact]
public void Build_ShouldCreateRecursiveTree_FromCompositeConfigure()
{
    var root = new TestCompositeConfigure { Name = "Root" };
    root.AddItem(new TestConfigure { Name = "ChildA" });
    var sut = new ConfigTreeBuilder();

    var nodes = sut.Build(new[] { root });

    nodes.Should().ContainSingle();
    nodes[0].Children.Should().ContainSingle();
    nodes[0].Children[0].DisplayName.Should().Be("ChildA");
}
```

**Step 2: Run test to verify it fails**

Run: `dotnet test tests\CNS.Core.Configuration.Tests\CNS.Core.Configuration.Tests.csproj --filter ConfigTreeBuilderTests --nologo`
Expected: FAIL with missing `ConfigTreeBuilder` / `ConfigTreeNode`.

**Step 3: Write minimal implementation**

- `ConfigTreeNode` 包含 `DisplayName`、`Target`、`Children`、`Key`。
- `ConfigTreeBuilder.Build(IReadOnlyList<IConfigure>)` 递归处理 `ICompositeConfigure.GetItems()`。

**Step 4: Run test to verify it passes**

Run: `dotnet test tests\CNS.Core.Configuration.Tests\CNS.Core.Configuration.Tests.csproj --filter ConfigTreeBuilderTests --nologo`
Expected: PASS

**Step 5: Commit**

```bash
git add demo/CNS.Core.Configuration.Demo/ViewModels/Items/ConfigTreeNode.cs demo/CNS.Core.Configuration.Demo/Services/ConfigTreeBuilder.cs demo/CNS.Core.Configuration.Demo/Services/Modules/ViewModelModule.cs tests/CNS.Core.Configuration.Tests/Tree/ConfigTreeBuilderTests.cs
git commit -m "feat: add config tree node model and builder"
```

### Task 3: Base 页面改造成树选择 + 属性面板绑定

**Files:**
- Modify: `demo/CNS.Core.Configuration.Demo/ViewModels/BaseConfigViewModel.cs`
- Modify: `demo/CNS.Core.Configuration.Demo/Views/BaseConfigView.axaml`

**Step 1: Write the failing test**

```csharp
[Fact]
public void SelectNode_ShouldExposeSelectedObject_ForPropertyGrid()
{
    var vm = CreateBaseVm();
    vm.BaseTreeNodes.Should().NotBeEmpty();

    vm.SelectedNode = vm.BaseTreeNodes[0];

    vm.SelectedObject.Should().BeSameAs(vm.SelectedNode.Target);
}
```

**Step 2: Run test to verify it fails**

Run: `dotnet test tests\CNS.Core.Configuration.Tests\CNS.Core.Configuration.Tests.csproj --filter BaseConfigTreeBindingTests --nologo`
Expected: FAIL with missing `BaseTreeNodes/SelectedNode/SelectedObject`.

**Step 3: Write minimal implementation**

- VM 新增：
  - `ObservableCollection<ConfigTreeNode> BaseTreeNodes`
  - `ConfigTreeNode? SelectedNode`
  - `object? SelectedObject`（PropertyGrid 绑定）
- 初始化时基于 `IBaseConfiguration.Sections` 构建树。
- 选中节点时更新 `SelectedObject`。

**Step 4: Run test to verify it passes**

Run: `dotnet test tests\CNS.Core.Configuration.Tests\CNS.Core.Configuration.Tests.csproj --filter BaseConfigTreeBindingTests --nologo`
Expected: PASS

**Step 5: Commit**

```bash
git add demo/CNS.Core.Configuration.Demo/ViewModels/BaseConfigViewModel.cs demo/CNS.Core.Configuration.Demo/Views/BaseConfigView.axaml
git commit -m "refactor: bind base config ui to treeview and propertygrid"
```

### Task 4: Recipe 页面改造成树选择 + 属性面板绑定

**Files:**
- Modify: `demo/CNS.Core.Configuration.Demo/ViewModels/RecipeConfigViewModel.cs`
- Modify: `demo/CNS.Core.Configuration.Demo/Views/RecipeConfigView.axaml`

**Step 1: Write the failing test**

```csharp
[Fact]
public void RecipeTree_SelectNode_ShouldUpdateSelectedObject()
{
    var vm = CreateRecipeVm();
    vm.RecipeTreeNodes.Should().NotBeEmpty();

    vm.SelectedNode = vm.RecipeTreeNodes[0];

    vm.SelectedObject.Should().BeSameAs(vm.SelectedNode.Target);
}
```

**Step 2: Run test to verify it fails**

Run: `dotnet test tests\CNS.Core.Configuration.Tests\CNS.Core.Configuration.Tests.csproj --filter RecipeConfigTreeBindingTests --nologo`
Expected: FAIL with missing tree binding members.

**Step 3: Write minimal implementation**

- VM 新增 `RecipeTreeNodes/SelectedNode/SelectedObject`。
- 树来源固定 `IRecipeConfiguration.Sections`。
- 保留原配方 CRUD 命令区，但参数编辑统一交给 PropertyGrid。

**Step 4: Run test to verify it passes**

Run: `dotnet test tests\CNS.Core.Configuration.Tests\CNS.Core.Configuration.Tests.csproj --filter RecipeConfigTreeBindingTests --nologo`
Expected: PASS

**Step 5: Commit**

```bash
git add demo/CNS.Core.Configuration.Demo/ViewModels/RecipeConfigViewModel.cs demo/CNS.Core.Configuration.Demo/Views/RecipeConfigView.axaml
git commit -m "refactor: bind recipe config ui to treeview and propertygrid"
```

### Task 5: 强化“指针不变”回归测试并完成文档同步

**Files:**
- Create: `tests/CNS.Core.Configuration.Tests/Recipe/RecipePointerStabilityTests.cs`
- Create: `tests/CNS.Core.Configuration.Tests/Store/BaseLoadPointerStabilityTests.cs`
- Modify: `CHANGELOG.md`

**Step 1: Write the failing test**

```csharp
[Fact]
public async Task SwitchAsync_ShouldKeepSameInstance_AndUpdateProperties()
{
    var existing = new TestRecipeConfigure { Name = "R", Speed = 100 };
    var beforeRef = existing;
    // 准备目标内容 Speed=200，执行 Switch/Load
    // ...
    ReferenceEquals(beforeRef, existing).Should().BeTrue();
    existing.Speed.Should().Be(200);
}
```

**Step 2: Run test to verify it fails**

Run: `dotnet test tests\CNS.Core.Configuration.Tests\CNS.Core.Configuration.Tests.csproj --filter PointerStability --nologo`
Expected: FAIL before wiring tests to real switch/load flow.

**Step 3: Write minimal implementation**

- 如测试暴露问题，仅在最小范围修复（优先复用现有 `ConfigureCloner.CopyProperties` / `_mapper.Map` 路径）。
- 不引入替换实例的逻辑。

**Step 4: Run full tests/build**

Run:

```bash
dotnet test tests\CNS.Core.Configuration.Tests\CNS.Core.Configuration.Tests.csproj --nologo
dotnet test tests\CNS.Core.Configuration.Autofac.Tests\CNS.Core.Configuration.Autofac.Tests.csproj --nologo
dotnet build demo\CNS.Core.Configuration.Demo\CNS.Core.Configuration.Demo.csproj --nologo
```

Expected: 全部 PASS

**Step 5: Commit**

```bash
git add tests/CNS.Core.Configuration.Tests/Recipe/RecipePointerStabilityTests.cs tests/CNS.Core.Configuration.Tests/Store/BaseLoadPointerStabilityTests.cs CHANGELOG.md
git commit -m "test: add pointer stability regression coverage for base and recipe"
```

