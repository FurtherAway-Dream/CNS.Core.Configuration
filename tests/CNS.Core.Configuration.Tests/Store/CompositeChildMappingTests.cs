using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Recipe;
using CNS.Core.Result;
using FluentAssertions;
using Moq;
using Xunit;

namespace CNS.Core.Configuration.Tests.Store;

/// <summary>
/// 复合配置子项映射回归测试。
/// </summary>
public sealed class CompositeChildMappingTests
{
    /// <summary>
    /// 验证 BaseConfiguration.LoadAsync 应更新复合配置子项属性且保持子项引用稳定。
    /// </summary>
    [Fact]
    public async Task BaseLoadAsync_ShouldUpdateCompositeChildAndKeepReference()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"CompositeLoad_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var filePath = Path.Combine(tempDir, "base.json");
            await File.WriteAllTextAsync(filePath, "{}");

            var existing = CreateRoot(strobeWidth: 500);
            var existingChildRef = existing.Children[0];
            var incoming = CreateRoot(strobeWidth: 501);

            var serializer = new Mock<IConfigureSerializer>();
            serializer
                .Setup(x => x.DeserializeAllAsync(filePath, It.IsAny<CancellationToken>()))
                .ReturnsAsync(RecordResult<DeserializationReport>.CreateSuccess(new DeserializationReport
                {
                    Success = true,
                    Sections = [incoming],
                }));

            var store = new CNS.Core.Configuration.Base.BaseConfiguration(filePath, serializer.Object);
            store.Register(existing);

            var result = await store.LoadAsync();

            result.IsSuccess.Should().BeTrue();
            var resolved = store.Get<TestLightController>();
            resolved.Should().BeSameAs(existing);
            resolved!.Children[0].Should().BeSameAs(existingChildRef);
            resolved.Children[0].StrobeWidth.Should().Be(501);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    /// <summary>
    /// 验证 RecipeConfiguration.SwitchAsync 应更新复合配置子项属性且保持子项引用稳定。
    /// </summary>
    [Fact]
    public async Task RecipeSwitchAsync_ShouldUpdateCompositeChildAndKeepReference()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"CompositeSwitch_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var defaultPath = Path.Combine(tempDir, "default.json");
            var recipePath = Path.Combine(tempDir, "recipe_001.json");
            await File.WriteAllTextAsync(recipePath, "{}");

            var existing = CreateRoot(strobeWidth: 500);
            var existingChildRef = existing.Children[0];
            var incoming = CreateRoot(strobeWidth: 501);

            var serializer = new Mock<IConfigureSerializer>();
            serializer
                .Setup(x => x.DeserializeAllAsync(recipePath, It.IsAny<CancellationToken>()))
                .ReturnsAsync(RecordResult<DeserializationReport>.CreateSuccess(new DeserializationReport
                {
                    Success = true,
                    Sections = [incoming],
                }));

            var store = new RecipeConfiguration(defaultPath, serializer.Object);
            store.Register(existing);

            var result = await store.SwitchAsync("recipe_001");

            result.IsSuccess.Should().BeTrue();
            var resolved = store.Get<TestLightController>();
            resolved.Should().BeSameAs(existing);
            resolved!.Children[0].Should().BeSameAs(existingChildRef);
            resolved.Children[0].StrobeWidth.Should().Be(501);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    private static TestLightController CreateRoot(int strobeWidth)
    {
        var child = new TestLightChannel
        {
            ChannelIndex = 1,
            StrobeWidth = strobeWidth,
        };
        var root = new TestLightController();
        root.Add(child);
        return root;
    }

    // ── C5：孤立项保留 ─────────────────────────────────────────────────────────────

    /// <summary>C5: 源配置比目标少子项时，多余的 live 子项应被保留而非删除</summary>
    [Fact]
    public async Task BaseLoadAsync_ShouldKeepOrphanedChildren_WhenSourceHasFewerItems()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"OrphanTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var filePath = Path.Combine(tempDir, "base.json");
            await File.WriteAllTextAsync(filePath, "{}");

            // Destination: 两个子项（ChannelIndex 1 和 2）
            var child1 = new TestLightChannel { ChannelIndex = 1, StrobeWidth = 100 };
            var child2 = new TestLightChannel { ChannelIndex = 2, StrobeWidth = 200 };
            var existingComposite = new TestLightController();
            existingComposite.Add(child1);
            existingComposite.Add(child2);

            // Source (from file): 只有 ChannelIndex=1 的子项
            var child1Updated = new TestLightChannel { ChannelIndex = 1, StrobeWidth = 999 };
            var incomingComposite = new TestLightController();
            incomingComposite.Add(child1Updated);

            var serializer = new Mock<IConfigureSerializer>();
            serializer
                .Setup(x => x.DeserializeAllAsync(filePath, It.IsAny<CancellationToken>()))
                .ReturnsAsync(RecordResult<DeserializationReport>.CreateSuccess(new DeserializationReport
                {
                    Success = true,
                    Sections = [incomingComposite],
                }));

            var store = new CNS.Core.Configuration.Base.BaseConfiguration(filePath, serializer.Object);
            store.Register(existingComposite);

            // Act
            var result = await store.LoadAsync();

            // Assert
            result.IsSuccess.Should().BeTrue();
            var resolved = store.Get<TestLightController>();
            resolved.Should().NotBeNull();
            resolved!.Children.Should().HaveCount(2, "孤立子项（ChannelIndex=2）应被保留，不应删除");
            resolved.Children.Should().ContainSingle(c => c.ChannelIndex == 1 && c.StrobeWidth == 999);
            resolved.Children.Should().ContainSingle(c => c.ChannelIndex == 2 && c.StrobeWidth == 200);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    // ── S4：GetAll<T> 递归搜索子树 ──────────────────────────────────────────────────

    /// <summary>S4: GetAll&lt;T&gt; 应能找到 Composite 子节点中的子项，而不只看顶层</summary>
    [Fact]
    public void GetAll_ShouldFindChildrenOfCompositeItems()
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"s4test_{Guid.NewGuid():N}.json");

        var ch1 = new TestLightChannel { ChannelIndex = 1, StrobeWidth = 100 };
        var ch2 = new TestLightChannel { ChannelIndex = 2, StrobeWidth = 200 };
        var composite = new TestLightController();
        composite.Add(ch1);
        composite.Add(ch2);

        var serializer = new Mock<IConfigureSerializer>();
        var store = new CNS.Core.Configuration.Base.BaseConfiguration(filePath, serializer.Object);
        store.Register(composite);

        // Act
        var channels = store.GetAll<TestLightChannel>();

        // Assert
        channels.Should().HaveCount(2, "GetAll<TestLightChannel>() 应递归查找 TestLightController 的子项");
        channels.Should().ContainSingle(c => c.ChannelIndex == 1);
        channels.Should().ContainSingle(c => c.ChannelIndex == 2);
    }

    private sealed class TestLightController : CompositeConfigureBase<TestLightChannel>, IBaseConfigure
    {
    }

    private sealed class TestLightChannel : ConfigureBase
    {
        private int _channelIndex;
        private int _strobeWidth;

        public int ChannelIndex
        {
            get => _channelIndex;
            set
            {
                if (_channelIndex == value)
                    return;

                _channelIndex = value;
                InvalidateKey();
                MarkDirty();
            }
        }

        public int StrobeWidth
        {
            get => _strobeWidth;
            set
            {
                if (_strobeWidth == value)
                    return;

                _strobeWidth = value;
                MarkDirty();
            }
        }

        protected override Guid CreateKeyIdentity() => CNS.Core.Identity.IdentityGenerator.Create<TestLightChannel>(ChannelIndex);
    }

    // ── MapCompositeItemsByIndex C5 一致性（Index 路径也不能删孤立项）─────────────────

    /// <summary>
    /// 当子项 Key 重复时（触发 Index 路径），Source 比 Destination 少的子项应保留（不删除），而非删除。
    /// </summary>
    [Fact]
    public async Task BaseLoadAsync_ShouldKeepOrphanedChildren_InIndexBasedMappingPath()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"OrphanIndexTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var filePath = Path.Combine(tempDir, "base.json");
            await File.WriteAllTextAsync(filePath, "{}");

            // 使用无 Key 重写的 channel（全部相同 Key），触发 HasDuplicateKeys → Index 路径
            var existingComposite = new TestKeylessController();
            existingComposite.Add(new TestKeylessChannel { StrobeWidth = 100 });
            existingComposite.Add(new TestKeylessChannel { StrobeWidth = 200 });
            existingComposite.Add(new TestKeylessChannel { StrobeWidth = 300 });

            // Source 只有 1 个（比 destination 少 2 个，会触发 index-based 孤立项删除 bug）
            var incomingComposite = new TestKeylessController();
            incomingComposite.Add(new TestKeylessChannel { StrobeWidth = 999 });

            var serializer = new Mock<IConfigureSerializer>();
            serializer
                .Setup(x => x.DeserializeAllAsync(filePath, It.IsAny<CancellationToken>()))
                .ReturnsAsync(RecordResult<DeserializationReport>.CreateSuccess(new DeserializationReport
                {
                    Success = true,
                    Sections = [incomingComposite],
                }));

            var store = new CNS.Core.Configuration.Base.BaseConfiguration(filePath, serializer.Object);
            store.Register(existingComposite);

            var result = await store.LoadAsync();

            result.IsSuccess.Should().BeTrue();
            var resolved = store.Get<TestKeylessController>();
            resolved.Should().NotBeNull();
            resolved!.Children.Should().HaveCount(3,
                "Index 路径孤立项（StrobeWidth=200 和 StrobeWidth=300）也不应被删除");
            resolved.Children.First().StrobeWidth.Should().Be(999, "第一个子项应被更新为 Source 值");
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    // ── SwitchAsync 3 层嵌套映射 ──────────────────────────────────────────────────────

    /// <summary>
    /// SwitchAsync 应正确映射 3 层嵌套复合结构中所有层的属性
    /// </summary>
    [Fact]
    public async Task SwitchAsync_ShouldMapAllThreeLevels_WhenThreeLevelNesting()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"Switch3Level_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var filePath = Path.Combine(tempDir, "default.json");
            var recipePath = Path.Combine(tempDir, "recipe_A.json");
            await File.WriteAllTextAsync(filePath, "{}");
            await File.WriteAllTextAsync(recipePath, "{}"); // 文件需存在，内容由 Mock 提供

            // ── Live DI 3层结构
            var liveCh1 = new TestLightChannel { ChannelIndex = 1, StrobeWidth = 100 };
            var liveCh2 = new TestLightChannel { ChannelIndex = 2, StrobeWidth = 200 };
            var liveCtrl = new TestLightController();
            liveCtrl.Add(liveCh1);
            liveCtrl.Add(liveCh2);
            var liveGroup = new TestLightGroup();
            liveGroup.Add(liveCtrl);

            // ── Recipe file: 同结构，数值不同
            var fileCh1 = new TestLightChannel { ChannelIndex = 1, StrobeWidth = 501 };
            var fileCh2 = new TestLightChannel { ChannelIndex = 2, StrobeWidth = 502 };
            var fileCtrl = new TestLightController();
            fileCtrl.Add(fileCh1);
            fileCtrl.Add(fileCh2);
            var fileGroup = new TestLightGroup();
            fileGroup.Add(fileCtrl);

            var serializer = new Mock<IConfigureSerializer>();
            serializer
                .Setup(x => x.DeserializeAllAsync(recipePath, It.IsAny<CancellationToken>()))
                .ReturnsAsync(RecordResult<DeserializationReport>.CreateSuccess(new DeserializationReport
                {
                    Success = true,
                    Sections = [fileGroup],
                }));

            var store = new RecipeConfiguration(filePath, serializer.Object);
            store.Register(liveGroup);

            var result = await store.SwitchAsync("recipe_A", recipePath);

            result.IsSuccess.Should().BeTrue();
            // 验证引用未改变（pointer stability）
            var resolvedGroup = store.Get<TestLightGroup>();
            resolvedGroup.Should().BeSameAs(liveGroup, "顶层 Group 引用应稳定");
            resolvedGroup!.Children[0].Should().BeSameAs(liveCtrl, "第二层 Controller 引用应稳定");
            resolvedGroup.Children[0].Children[0].Should().BeSameAs(liveCh1, "第三层 Channel 引用应稳定");
            // 验证属性更新
            liveCh1.StrobeWidth.Should().Be(501, "第三层属性应被更新");
            liveCh2.StrobeWidth.Should().Be(502, "第三层属性应被更新");
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    // ── I1 OnChildAdded 钩子 ──────────────────────────────────────────────────────────

    /// <summary>
    /// I1: AddItem 应调用 OnChildAdded 钩子，允许子类在添加子项时执行自定义逻辑
    /// </summary>
    [Fact]
    public void AddItem_ShouldCallOnChildAdded_WhenItemIsAdded()
    {
        var parent = new TestControllerWithHook();
        var channel = new TestLightChannel { ChannelIndex = 1 };

        parent.Add(channel);

        parent.OnChildAddedCalled.Should().BeTrue("AddItem 应触发 OnChildAdded 钩子");
        parent.LastAddedChild.Should().BeSameAs(channel, "OnChildAdded 应接收正确的子项引用");
    }

    // ── I3 AddItem 去重 ───────────────────────────────────────────────────────────────

    /// <summary>
    /// I3: AddItem 添加相同 Key 的子项时应忽略重复（不添加两次）
    /// </summary>
    [Fact]
    public void AddItem_ShouldNotAddDuplicate_WhenSameKeyExists()
    {
        var parent = new TestLightController();
        var channel = new TestLightChannel { ChannelIndex = 1, StrobeWidth = 100 };

        parent.Add(channel);
        parent.Add(channel); // 重复添加同一实例

        parent.Children.Should().HaveCount(1, "相同 Key 的子项不应重复添加");
    }

    private sealed class TestLightGroup
        : CompositeConfigureBase<TestLightController>, IBaseConfigure
    {
    }

    /// <summary>用于 OnChildAdded 钩子测试的 Controller</summary>
    private sealed class TestControllerWithHook : CompositeConfigureBase<TestLightChannel>, IBaseConfigure
    {
        public bool OnChildAddedCalled { get; private set; }
        public TestLightChannel? LastAddedChild { get; private set; }

        protected override void OnChildAdded(TestLightChannel item)
        {
            OnChildAddedCalled = true;
            LastAddedChild = item;
        }
    }

    /// <summary>用于触发 HasDuplicateKeys（所有实例 Key 相同）的 channel</summary>
    private sealed class TestKeylessChannel : ConfigureBase
    {
        private int _strobeWidth;
        public int StrobeWidth
        {
            get => _strobeWidth;
            set => SetConfigProperty(ref _strobeWidth, value);
        }
        // 不重写 CreateKeyIdentity → 所有实例共享同一类型名 Key → 触发 HasDuplicateKeys
    }

    private sealed class TestKeylessController : CompositeConfigureBase<TestKeylessChannel>, IBaseConfigure
    {
    }
}
