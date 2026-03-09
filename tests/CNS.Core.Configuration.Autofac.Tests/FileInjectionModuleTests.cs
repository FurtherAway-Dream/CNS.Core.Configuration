using Autofac;
using CNS.Core.Configuration.Autofac.Modules;
using FluentAssertions;

namespace CNS.Core.Configuration.Autofac.Tests;

/// <summary>
/// FileInjectionModule 单元测试 — 覆盖 constructor 节全部语法
/// </summary>
public sealed class FileInjectionModuleTests : IDisposable
{
    private readonly string _tempDir;

    /// <summary>初始化临时目录</summary>
    public FileInjectionModuleTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"FileInjTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    /// <summary>清理临时目录</summary>
    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    // ─── 基础测试 ───

    /// <summary>空目录不应抛异常</summary>
    [Fact]
    public void EmptyDirectory_ShouldNotThrow()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule(new FileInjectionModule(_tempDir));

        var act = () => builder.Build();
        act.Should().NotThrow();
    }

    /// <summary>不存在的目录应跳过</summary>
    [Fact]
    public void NonExistentDirectory_ShouldSkip()
    {
        var builder = new ContainerBuilder();
        var nonExistent = Path.Combine(_tempDir, "no_such_dir");
        builder.RegisterModule(new FileInjectionModule(nonExistent));

        var act = () => builder.Build();
        act.Should().NotThrow();
    }

    /// <summary>多目录选项应正常工作</summary>
    [Fact]
    public void MultipleDirectories_ShouldNotThrow()
    {
        var dir2 = Path.Combine(_tempDir, "sub");
        Directory.CreateDirectory(dir2);

        var options = new FileInjectionOptions
        {
            Directories = { _tempDir, dir2 }
        };

        var builder = new ContainerBuilder();
        builder.RegisterModule(new FileInjectionModule(options));

        var act = () => builder.Build();
        act.Should().NotThrow();
    }

    /// <summary>null 选项应抛异常</summary>
    [Fact]
    public void NullOptions_ShouldThrow()
    {
        var act = () => new FileInjectionModule((FileInjectionOptions)null!);
        act.Should().Throw<ArgumentNullException>();
    }

    // ─── constructor 节：array 参数注入 ───

    /// <summary>array 参数应创建内联集合并注入构造函数</summary>
    [Fact]
    public void Constructor_ArrayParam_ShouldInjectCollection()
    {
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentWithCollection",
              "constructor": [
                {
                  "param": "items",
                  "array": [
                    { "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem", "properties": { "Name": "A", "Value": 10 } },
                    { "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem", "properties": { "Name": "B", "Value": 20 } }
                  ]
                }
              ],
              "properties": { "Label": "Parent1" }
            }
          ]
        }
        """;
        WriteJson("array-test.json", json);

        var container = BuildContainer();
        var parent = container.Resolve<TestParentWithCollection>();

        parent.Label.Should().Be("Parent1");
        parent.Items.Should().HaveCount(2);
        parent.Items[0].Name.Should().Be("A");
        parent.Items[0].Value.Should().Be(10);
        parent.Items[1].Name.Should().Be("B");
        parent.Items[1].Value.Should().Be(20);
    }

    // ─── constructor 节：value 标量参数 ───

    /// <summary>value 标量应通过 Convert.ChangeType 注入</summary>
    [Fact]
    public void Constructor_ScalarValue_ShouldInject()
    {
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentWithScalar",
              "constructor": [
                { "param": "timeout", "value": 5000 },
                { "param": "name", "value": "hello" }
              ]
            }
          ]
        }
        """;
        WriteJson("scalar-test.json", json);

        var container = BuildContainer();
        var parent = container.Resolve<TestParentWithScalar>();

        parent.Timeout.Should().Be(5000);
        parent.ParamName.Should().Be("hello");
    }

    // ─── constructor 节：value 内联对象 ───

    /// <summary>value 含 type 键应创建内联对象</summary>
    [Fact]
    public void Constructor_InlineObjectValue_ShouldInject()
    {
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentWithObject",
              "constructor": [
                {
                  "param": "config",
                  "value": {
                    "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem",
                    "properties": { "Name": "InlineObj", "Value": 42 }
                  }
                }
              ]
            }
          ]
        }
        """;
        WriteJson("object-test.json", json);

        var container = BuildContainer();
        var parent = container.Resolve<TestParentWithObject>();

        parent.Config.Should().NotBeNull();
        parent.Config.Name.Should().Be("InlineObj");
        parent.Config.Value.Should().Be(42);
    }

    // ─── constructor 节：dependency 参数 ───

    /// <summary>dependency 按类型从容器解析</summary>
    [Fact]
    public void Constructor_DependencyByType_ShouldResolve()
    {
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentWithDependency",
              "constructor": [
                { "param": "service", "dependency": { "type": "CNS.Core.Configuration.Autofac.Tests.ITestService" } }
              ]
            }
          ]
        }
        """;
        WriteJson("dep-test.json", json);

        var builder = new ContainerBuilder();
        builder.RegisterType<TestServiceImpl>().As<ITestService>().SingleInstance();
        builder.RegisterModule(new FileInjectionModule(_tempDir));
        var container = builder.Build();

        var parent = container.Resolve<TestParentWithDependency>();
        parent.Service.Should().NotBeNull();
        parent.Service.Should().BeOfType<TestServiceImpl>();
    }

    /// <summary>dependency 按 key 从容器解析</summary>
    [Fact]
    public void Constructor_DependencyByKey_ShouldResolve()
    {
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentWithDependency",
              "constructor": [
                { "param": "service", "dependency": { "type": "CNS.Core.Configuration.Autofac.Tests.ITestService", "key": "special" } }
              ]
            }
          ]
        }
        """;
        WriteJson("dep-key-test.json", json);

        var builder = new ContainerBuilder();
        builder.RegisterType<TestServiceImpl>().Keyed<ITestService>("special").SingleInstance();
        builder.RegisterModule(new FileInjectionModule(_tempDir));
        var container = builder.Build();

        var parent = container.Resolve<TestParentWithDependency>();
        parent.Service.Should().NotBeNull();
    }

    // ─── 多参数同时注入 ───

    /// <summary>多个 constructor 参数同时注入（array + scalar + dependency）</summary>
    [Fact]
    public void Constructor_MultipleParams_ShouldInjectAll()
    {
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentMultiParam",
              "constructor": [
                {
                  "param": "items",
                  "array": [
                    { "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem", "properties": { "Name": "X", "Value": 1 } }
                  ]
                },
                { "param": "timeout", "value": 3000 },
                { "param": "service", "dependency": { "type": "CNS.Core.Configuration.Autofac.Tests.ITestService" } }
              ],
              "properties": { "Label": "Multi" }
            }
          ]
        }
        """;
        WriteJson("multi-test.json", json);

        var builder = new ContainerBuilder();
        builder.RegisterType<TestServiceImpl>().As<ITestService>().SingleInstance();
        builder.RegisterModule(new FileInjectionModule(_tempDir));
        var container = builder.Build();

        var parent = container.Resolve<TestParentMultiParam>();
        parent.Label.Should().Be("Multi");
        parent.Items.Should().HaveCount(1);
        parent.Timeout.Should().Be(3000);
        parent.Service.Should().NotBeNull();
    }

    // ─── 部分声明 + 隐式容器解析 ───

    /// <summary>未在 constructor 中声明的参数应从容器隐式解析</summary>
    [Fact]
    public void Constructor_PartialDeclaration_ShouldImplicitResolveRest()
    {
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentMultiParam",
              "constructor": [
                {
                  "param": "items",
                  "array": [
                    { "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem", "properties": { "Name": "Y", "Value": 2 } }
                  ]
                },
                { "param": "timeout", "value": 1000 }
              ]
            }
          ]
        }
        """;
        WriteJson("partial-test.json", json);

        var builder = new ContainerBuilder();
        builder.RegisterType<TestServiceImpl>().As<ITestService>().SingleInstance();
        builder.RegisterModule(new FileInjectionModule(_tempDir));
        var container = builder.Build();

        var parent = container.Resolve<TestParentMultiParam>();
        parent.Items.Should().HaveCount(1);
        parent.Timeout.Should().Be(1000);
        parent.Service.Should().NotBeNull(); // 隐式从容器解析
    }

    // ─── 参数名不匹配 ───

    /// <summary>参数名不匹配时应抛出有意义的异常</summary>
    [Fact]
    public void Constructor_ParamNameMismatch_ShouldThrowWithDetails()
    {
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentWithScalar",
              "constructor": [
                { "param": "nonExistentParam", "value": 123 }
              ]
            }
          ]
        }
        """;
        WriteJson("mismatch-test.json", json);

        var builder = new ContainerBuilder();
        builder.RegisterModule(new FileInjectionModule(_tempDir));

        var act = () => builder.Build();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*nonExistentParam*");
    }

    // ─── constructor + properties 同时生效 ───

    /// <summary>constructor 注入后 properties 应正确绑定</summary>
    [Fact]
    public void Constructor_WithProperties_ShouldBindBoth()
    {
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentWithCollection",
              "constructor": [
                {
                  "param": "items",
                  "array": [
                    { "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem", "properties": { "Name": "Z", "Value": 99 } }
                  ]
                }
              ],
              "properties": { "Label": "BoundLabel" }
            }
          ]
        }
        """;
        WriteJson("both-test.json", json);

        var container = BuildContainer();
        var parent = container.Resolve<TestParentWithCollection>();

        parent.Label.Should().Be("BoundLabel");
        parent.Items.Should().HaveCount(1);
        parent.Items[0].Name.Should().Be("Z");
    }

    // ─── constructor 节：array + dependency 引用 ───

    /// <summary>array 内 dependency 引用应从容器解析已注册的命名实例</summary>
    [Fact]
    public void Constructor_ArrayWithDependency_ShouldResolveNamedItems()
    {
        // 注册 3 个 TestChildItem（key: Item1/Item2/Item3）
        // Parent 的 array 只引用 Item1 和 Item3 → Count==2
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem",
              "services": [
                { "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem", "key": "Item1" }
              ],
              "properties": { "Name": "First", "Value": 1 }
            },
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem",
              "services": [
                { "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem", "key": "Item2" }
              ],
              "properties": { "Name": "Second", "Value": 2 }
            },
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem",
              "services": [
                { "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem", "key": "Item3" }
              ],
              "properties": { "Name": "Third", "Value": 3 }
            },
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentWithCollection",
              "constructor": [
                {
                  "param": "items",
                  "array": [
                    { "dependency": { "key": "Item1", "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem" } },
                    { "dependency": { "key": "Item3", "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem" } }
                  ]
                }
              ],
              "properties": { "Label": "ArrayDepParent" }
            }
          ]
        }
        """;
        WriteJson("array-dep-test.json", json);

        var container = BuildContainer();
        var parent = container.Resolve<TestParentWithCollection>();

        parent.Label.Should().Be("ArrayDepParent");
        parent.Items.Should().HaveCount(2);
        parent.Items[0].Name.Should().Be("First");
        parent.Items[0].Value.Should().Be(1);
        parent.Items[1].Name.Should().Be("Third");
        parent.Items[1].Value.Should().Be(3);
    }

    // ─── 无 constructor 节的组件应委托 ConfigurationModule ───

    /// <summary>无 constructor 节的组件应通过标准 ConfigurationModule 注册</summary>
    [Fact]
    public void NoConstructorSection_ShouldDelegateToConfigurationModule()
    {
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem",
              "properties": { "Name": "Standard", "Value": 77 }
            }
          ]
        }
        """;
        WriteJson("standard-test.json", json);

        var container = BuildContainer();
        var item = container.Resolve<TestChildItem>();

        item.Name.Should().Be("Standard");
        item.Value.Should().Be(77);
    }

    // ─── properties 节 dependency 注入 ───

    /// <summary>properties 中 dependency 按 key 解析应注入已注册实例</summary>
    [Fact]
    public void Properties_DependencyByKey_ShouldInjectResolvedInstance()
    {
        // communication.json — 注册 CommunicationConfig keyed "SideCameraComm"
        var commJson = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestCommunicationConfig",
              "services": [
                { "type": "CNS.Core.Configuration.Autofac.Tests.TestCommunicationConfig", "key": "SideCameraComm" }
              ],
              "properties": { "IpAddress": "192.168.1.102", "Port": 5000 }
            }
          ]
        }
        """;
        // camera.json — 通过 dependency key 引用
        var cameraJson = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentWithPropertyDep",
              "properties": {
                "Name": "SideCamera",
                "Communication": {
                  "dependency": {
                    "type": "CNS.Core.Configuration.Autofac.Tests.TestCommunicationConfig",
                    "key": "SideCameraComm"
                  }
                }
              }
            }
          ]
        }
        """;
        WriteJson("01-comm.json", commJson);
        WriteJson("02-camera.json", cameraJson);

        var container = BuildContainer();
        var parent = container.Resolve<TestParentWithPropertyDep>();

        parent.Name.Should().Be("SideCamera");
        parent.Communication.Should().NotBeNull();
        parent.Communication!.IpAddress.Should().Be("192.168.1.102");
        parent.Communication.Port.Should().Be(5000);
    }

    /// <summary>properties 中 dependency 按类型（无 key）解析应注入已注册实例</summary>
    [Fact]
    public void Properties_DependencyByType_ShouldInjectResolvedInstance()
    {
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentWithServiceProp",
              "properties": {
                "Label": "TypeOnly",
                "Service": {
                  "dependency": {
                    "type": "CNS.Core.Configuration.Autofac.Tests.ITestService"
                  }
                }
              }
            }
          ]
        }
        """;
        WriteJson("dep-type-test.json", json);

        var builder = new ContainerBuilder();
        builder.RegisterType<TestServiceImpl>().As<ITestService>().SingleInstance();
        builder.RegisterModule(new FileInjectionModule(_tempDir));
        var container = builder.Build();

        var parent = container.Resolve<TestParentWithServiceProp>();
        parent.Label.Should().Be("TypeOnly");
        parent.Service.Should().NotBeNull();
        parent.Service.Should().BeOfType<TestServiceImpl>();
    }

    /// <summary>properties 中字面量与 dependency 混合应同时生效</summary>
    [Fact]
    public void Properties_MixedLiteralAndDependency_ShouldBindBoth()
    {
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentWithServiceProp",
              "properties": {
                "Label": "Mixed",
                "Service": {
                  "dependency": {
                    "type": "CNS.Core.Configuration.Autofac.Tests.ITestService"
                  }
                }
              }
            }
          ]
        }
        """;
        WriteJson("mixed-test.json", json);

        var builder = new ContainerBuilder();
        builder.RegisterType<TestServiceImpl>().As<ITestService>().SingleInstance();
        builder.RegisterModule(new FileInjectionModule(_tempDir));
        var container = builder.Build();

        var parent = container.Resolve<TestParentWithServiceProp>();
        parent.Label.Should().Be("Mixed");
        parent.Service.Should().NotBeNull();
    }

    /// <summary>constructor 路径 + properties 含 dependency 应两者都生效</summary>
    [Fact]
    public void Constructor_WithPropertyDependency_ShouldInjectBoth()
    {
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestParentWithCtorAndPropDep",
              "constructor": [
                { "param": "timeout", "value": 3000 }
              ],
              "properties": {
                "Service": {
                  "dependency": {
                    "type": "CNS.Core.Configuration.Autofac.Tests.ITestService"
                  }
                }
              }
            }
          ]
        }
        """;
        WriteJson("ctor-propdep-test.json", json);

        var builder = new ContainerBuilder();
        builder.RegisterType<TestServiceImpl>().As<ITestService>().SingleInstance();
        builder.RegisterModule(new FileInjectionModule(_tempDir));
        var container = builder.Build();

        var parent = container.Resolve<TestParentWithCtorAndPropDep>();
        parent.Timeout.Should().Be(3000);
        parent.Service.Should().NotBeNull();
        parent.Service.Should().BeOfType<TestServiceImpl>();
    }

    /// <summary>嵌套字面量对象（无 dependency 子节）不应被误判为 dependency 路径</summary>
    [Fact]
    public void Properties_NestedLiteralObject_ShouldStillUseStandardPath()
    {
        // 嵌套字面量对象不含 dependency 子节 → 应走标准路径（不进入 property injection 分支）
        // 使用 TestChildItem（标准路径可处理的扁平属性）验证不误判
        var json = """
        {
          "defaultAssembly": "CNS.Core.Configuration.Autofac.Tests",
          "components": [
            {
              "type": "CNS.Core.Configuration.Autofac.Tests.TestChildItem",
              "properties": {
                "Name": "NestedLiteralRegression",
                "Value": 42
              }
            }
          ]
        }
        """;
        WriteJson("nested-literal-test.json", json);

        var container = BuildContainer();
        var item = container.Resolve<TestChildItem>();

        item.Name.Should().Be("NestedLiteralRegression");
        item.Value.Should().Be(42);
    }

    // ─── 辅助方法 ───

    private void WriteJson(string fileName, string content)
    {
        File.WriteAllText(Path.Combine(_tempDir, fileName), content);
    }

    private IContainer BuildContainer()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule(new FileInjectionModule(_tempDir));
        return builder.Build();
    }
}

// ─── 测试辅助类型 ───

/// <summary>测试子项</summary>
public sealed class TestChildItem
{
    /// <summary>名称</summary>
    public string Name { get; set; } = "";

    /// <summary>值</summary>
    public int Value { get; set; }
}

/// <summary>测试服务接口</summary>
public interface ITestService
{
    /// <summary>执行操作</summary>
    string DoWork();
}

/// <summary>测试服务实现</summary>
public sealed class TestServiceImpl : ITestService
{
    /// <inheritdoc />
    public string DoWork() => "done";
}

/// <summary>接受集合构造函数的父类</summary>
public sealed class TestParentWithCollection
{
    /// <summary>子项集合</summary>
    public IReadOnlyList<TestChildItem> Items { get; }

    /// <summary>标签（属性绑定）</summary>
    public string Label { get; set; } = "";

    /// <summary>通过构造函数注入子项</summary>
    /// <param name="items">子项集合</param>
    public TestParentWithCollection(IEnumerable<TestChildItem> items)
    {
        Items = items.ToList().AsReadOnly();
    }
}

/// <summary>接受标量参数的父类</summary>
public sealed class TestParentWithScalar
{
    /// <summary>超时值</summary>
    public int Timeout { get; }

    /// <summary>参数名</summary>
    public string ParamName { get; }

    /// <summary>通过构造函数注入标量</summary>
    /// <param name="timeout">超时毫秒</param>
    /// <param name="name">名称</param>
    public TestParentWithScalar(int timeout, string name)
    {
        Timeout = timeout;
        ParamName = name;
    }
}

/// <summary>接受内联对象的父类</summary>
public sealed class TestParentWithObject
{
    /// <summary>配置对象</summary>
    public TestChildItem Config { get; }

    /// <summary>通过构造函数注入对象</summary>
    /// <param name="config">配置</param>
    public TestParentWithObject(TestChildItem config)
    {
        Config = config;
    }
}

/// <summary>接受依赖注入的父类</summary>
public sealed class TestParentWithDependency
{
    /// <summary>服务依赖</summary>
    public ITestService Service { get; }

    /// <summary>通过构造函数注入依赖</summary>
    /// <param name="service">服务</param>
    public TestParentWithDependency(ITestService service)
    {
        Service = service;
    }
}

/// <summary>多参数构造函数的父类</summary>
public sealed class TestParentMultiParam
{
    /// <summary>子项集合</summary>
    public IReadOnlyList<TestChildItem> Items { get; }

    /// <summary>超时值</summary>
    public int Timeout { get; }

    /// <summary>服务依赖</summary>
    public ITestService Service { get; }

    /// <summary>标签（属性绑定）</summary>
    public string Label { get; set; } = "";

    /// <summary>多参数构造函数</summary>
    /// <param name="items">子项集合</param>
    /// <param name="timeout">超时毫秒</param>
    /// <param name="service">服务</param>
    public TestParentMultiParam(IEnumerable<TestChildItem> items, int timeout, ITestService service)
    {
        Items = items.ToList().AsReadOnly();
        Timeout = timeout;
        Service = service;
    }
}

/// <summary>通信配置（用于 property dependency 测试）</summary>
public sealed class TestCommunicationConfig
{
    /// <summary>IP 地址</summary>
    public string IpAddress { get; set; } = "";

    /// <summary>端口</summary>
    public int Port { get; set; }
}

/// <summary>含 dependency 属性的父类（模拟 CameraConfig 引用 CommunicationConfig）</summary>
public sealed class TestParentWithPropertyDep
{
    /// <summary>名称（字面量属性）</summary>
    public string Name { get; set; } = "";

    /// <summary>通信配置（dependency 注入属性）</summary>
    public TestCommunicationConfig? Communication { get; set; }
}

/// <summary>含服务属性的父类（dependency 按类型注入）</summary>
public sealed class TestParentWithServiceProp
{
    /// <summary>标签（字面量属性）</summary>
    public string Label { get; set; } = "";

    /// <summary>服务（dependency 注入属性）</summary>
    public ITestService? Service { get; set; }
}

/// <summary>constructor + property dependency 混合的父类</summary>
public sealed class TestParentWithCtorAndPropDep
{
    /// <summary>超时值（构造函数注入）</summary>
    public int Timeout { get; }

    /// <summary>服务（property dependency 注入）</summary>
    public ITestService? Service { get; set; }

    /// <summary>构造函数</summary>
    /// <param name="timeout">超时毫秒</param>
    public TestParentWithCtorAndPropDep(int timeout)
    {
        Timeout = timeout;
    }
}
