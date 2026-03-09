# Base/Recipe 统一 TreeView + PropertyGrid 设计

## 背景

当前 Demo 的 Base/Recipe 页面是手工字段绑定，和配置对象模型耦合较深；用户希望界面不关心配置文件结构，直接基于对象树展示与编辑，并保持“对象指针不变、仅属性变化”的核心约束。

## 目标

1. Base 配置与 Recipe 配置都改为 `TreeView + PropertyGrid` 交互。
2. UI 只依赖对象树，不依赖具体配置文件名/文件结构。
3. 维持现有指针稳定语义：加载/切换后对象实例不替换，仅属性值更新。

## 方案对比

### 方案 A（选定）
- 引入成熟 Avalonia PropertyGrid NuGet。
- 自建 `ConfigTreeNode` 适配对象树（TreeView）。
- 右侧 PropertyGrid 绑定选中节点对象。

**优点**：落地快、风险低、适配性强。  
**缺点**：需引入第三方依赖并做少量适配封装。

### 方案 B
- 全自研 PropertyGrid（反射 + 编辑器模板）。

**优点**：完全可控。  
**缺点**：开发维护成本高，不符合当前交付效率目标。

### 方案 C
- 保留现有页面，仅局部改造成树 + 表单。

**优点**：改动小。  
**缺点**：长期一致性差，仍有大量手工字段维护。

## 架构设计

### 数据源分层
- Base 树：来自 `IBaseConfiguration.Sections`。
- Recipe 树：来自 `IRecipeConfiguration.Sections`。
- 不按文件组织，不读取“文件节点”概念。

### UI 结构
- 左侧：TreeView（层级对象导航）。
- 右侧：PropertyGrid（绑定 `SelectedNode.Target`）。
- Base/Recipe 两页保持同构交互与样式。

### 关键模型
- `ConfigTreeNode`
  - `DisplayName`
  - `Target`（object，指向真实配置对象）
  - `Children`（递归节点）
  - 可选：`Key`、`Tier`、`NodeType`

## 指针不变约束落实

依赖并复用现有机制：
- `ConfigurationStoreBase.LoadAsync`：按 Key 匹配后 `ConfigureCloner.CopyProperties`（不替换实例）。
- `RecipeConfiguration.SwitchAsync`：优先 `_mapper.Map(target, existing)`，否则 `ConfigureCloner.CopyProperties`（不替换实例）。

UI 侧规则：
- 切换/加载后刷新树节点显示与属性面板内容。
- 不以新对象替换 `SelectedNode.Target` 的实例引用。

## 错误处理

- 节点构建失败：显示错误状态文本并记录日志，保留其他可用节点。
- PropertyGrid 写入失败：显示错误消息，不吞异常上下文。
- 配方切换失败：保留当前选择与当前对象引用，避免 UI 指针跳变。

## 测试设计

1. 节点树构建测试：对象图可递归展开，显示名称正确。
2. 选择绑定测试：选中节点时 PropertyGrid 绑定目标正确。
3. 指针稳定测试：
   - 记录切换前对象引用。
   - 调用 Load/Switch。
   - 断言 `ReferenceEquals(before, after) == true`，且关键属性值已更新。

## 非目标

- 本次不重构底层序列化格式。
- 本次不改变 Base/Recipe 存储文件命名与目录结构。
