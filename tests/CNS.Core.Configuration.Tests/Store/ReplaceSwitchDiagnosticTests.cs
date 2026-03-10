using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Configuration.Mvvm;
using CNS.Core.Configuration.Recipe;
using CNS.Core.Result;
using FluentAssertions;
using Moq;
using Xunit;

namespace CNS.Core.Configuration.Tests.Store;

/// <summary>
/// 诊断测试：验证 Replace 策略 + 多层嵌套配方切换是否正确将文件值映射到 live 对象。
/// 场景还原用户报告问题：
///   1. 编辑 AOI高灵敏度 的某点 X 轴 Position=121, Acc=803
///   2. 切换到 AOI标准版（文件中该点为默认值 50/800）
///   3. 期望：live 对象 Position=50, Acc=800
///   现象：用户看到 Position=121, Acc=803 → 怀疑映射未生效
/// </summary>
public sealed class ReplaceSwitchDiagnosticTests
{
    // ── 诊断 1: Replace 策略下多层嵌套 SwitchAsync 是否正确更新 live 值 ────────────

    /// <summary>
    /// 核心场景：Station(Composite) → PointsCollection(Replace,BindableComposite) →
    ///           PointConfig(Composite) → AxisParam(Leaf)
    /// 切换配方后，live 对象的 AxisParam.Position 应变为文件中的值。
    /// </summary>
    [Fact]
    public async Task SwitchAsync_Replace_ShouldUpdateAxisPosition_InThreeLayerNesting()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"DiagSwitch_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var defaultPath = Path.Combine(tempDir, "default.json");
            var recipePath  = Path.Combine(tempDir, "aoi_standard.json");
            await File.WriteAllTextAsync(recipePath, "{}"); // content provided by Mock

            // ── Live DI 对象（AOI高灵敏度 已编辑后的状态）
            var liveAxis      = new DiagAxisParam { Index = 0, Name = "X轴", Position = 121, Acc = 803 };
            var livePoint     = new DiagPointConfig { Index = 1, Name = "固定示教点2" };
            livePoint.AddItem(liveAxis);
            var livePointsCol = new DiagStation1PointsConfig();   // Replace 策略
            livePointsCol.AddItem(livePoint);
            var liveStation   = new DiagStation1Configs();
            liveStation.AddItem(livePointsCol);
            var liveRoot      = new DiagProjectRecipeConfigs();
            liveRoot.Add(liveStation);

            // ── 文件中的 AOI标准版（默认值）
            var fileAxis      = new DiagAxisParam { Index = 0, Name = "X轴", Position = 50, Acc = 800 };
            var filePoint     = new DiagPointConfig { Index = 1, Name = "固定示教点2" };
            filePoint.AddItem(fileAxis);
            var filePointsCol = new DiagStation1PointsConfig();
            filePointsCol.AddItem(filePoint);
            var fileStation   = new DiagStation1Configs();
            fileStation.AddItem(filePointsCol);
            var fileRoot      = new DiagProjectRecipeConfigs();
            fileRoot.Add(fileStation);

            var serializer = new Mock<IConfigureSerializer>();
            serializer
                .Setup(x => x.DeserializeAllAsync(recipePath, It.IsAny<CancellationToken>()))
                .ReturnsAsync(RecordResult<DeserializationReport>.CreateSuccess(new DeserializationReport
                {
                    Success  = true,
                    Sections = [fileRoot],
                }));

            var store = new RecipeConfiguration(defaultPath, serializer.Object);
            store.Register(liveRoot);

            // Act
            var result = await store.SwitchAsync("aoi_standard", recipePath);

            // Assert
            result.IsSuccess.Should().BeTrue("切换应成功");

            // 顶层指针稳定性
            store.Get<DiagProjectRecipeConfigs>().Should().BeSameAs(liveRoot, "根节点引用应稳定");

            // Replace 策略后，Station1PointsConfig 的 Children 应包含新克隆对象
            var resolvedStation   = liveRoot.Children[0];
            var resolvedPointsCol = resolvedStation.Children[0] as DiagStation1PointsConfig;
            resolvedPointsCol.Should().NotBeNull();

            // ── 关键断言：Replace 后 PointConfig 的 X 轴 Position 和 Acc 应为文件中的值
            var resolvedPoints = resolvedPointsCol!.GetItems();
            resolvedPoints.Should().HaveCount(1, "Replace 策略应产生与文件中相同数量的点位");

            var resolvedPoint = resolvedPoints[0];
            resolvedPoint.Name.Should().Be("固定示教点2");
            (resolvedPoint as DiagPointConfig)!.Index.Should().Be(1);

            var resolvedAxes = ((ICompositeConfigure)resolvedPoint).GetItems();
            resolvedAxes.Should().HaveCount(1);
            var resolvedAxis = resolvedAxes[0] as DiagAxisParam;
            resolvedAxis.Should().NotBeNull();
            resolvedAxis!.Position.Should().Be(50, "切换到 AOI标准版 后 Position 应为文件中的默认值 50，不应保留旧值 121");
            resolvedAxis.Acc.Should().Be(800, "切换到 AOI标准版 后 Acc 应为文件中的默认值 800，不应保留旧值 803");
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    /// <summary>
    /// 补充：Replace 后 live Station1PointsConfig 实例应保持不变（指针稳定），
    /// 但其 Children 集合内容应替换为文件中的克隆。
    /// </summary>
    [Fact]
    public async Task SwitchAsync_Replace_LivePointsCollectionRef_ShouldBeStable()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"DiagPtr_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var defaultPath = Path.Combine(tempDir, "default.json");
            var recipePath  = Path.Combine(tempDir, "recipe.json");
            await File.WriteAllTextAsync(recipePath, "{}");

            var liveAxis      = new DiagAxisParam { Index = 0, Position = 99, Acc = 900 };
            var livePoint     = new DiagPointConfig { Index = 0 };
            livePoint.AddItem(liveAxis);
            var livePointsCol = new DiagStation1PointsConfig();
            livePointsCol.AddItem(livePoint);
            var liveStation   = new DiagStation1Configs();
            liveStation.AddItem(livePointsCol);
            var liveRoot      = new DiagProjectRecipeConfigs();
            liveRoot.Add(liveStation);

            var fileAxis      = new DiagAxisParam { Index = 0, Position = 10, Acc = 100 };
            var filePoint     = new DiagPointConfig { Index = 0 };
            filePoint.AddItem(fileAxis);
            var filePointsCol = new DiagStation1PointsConfig();
            filePointsCol.AddItem(filePoint);
            var fileStation   = new DiagStation1Configs();
            fileStation.AddItem(filePointsCol);
            var fileRoot      = new DiagProjectRecipeConfigs();
            fileRoot.Add(fileStation);

            var serializer = new Mock<IConfigureSerializer>();
            serializer
                .Setup(x => x.DeserializeAllAsync(recipePath, It.IsAny<CancellationToken>()))
                .ReturnsAsync(RecordResult<DeserializationReport>.CreateSuccess(new DeserializationReport
                {
                    Success  = true,
                    Sections = [fileRoot],
                }));

            var store = new RecipeConfiguration(defaultPath, serializer.Object);
            store.Register(liveRoot);

            // 记录切换前 live PointsConfig 引用
            var livePointsColRef = liveStation.Children[0];

            await store.SwitchAsync("recipe", recipePath);

            // Station1PointsConfig live 实例（集合容器）应为同一对象
            liveStation.Children[0].Should().BeSameAs(livePointsColRef, "Replace 策略只替换 Children 内容，容器对象本身引用应稳定");

            // 但集合内的 PointConfig 是新克隆，值来自文件
            var pts = liveStation.Children[0].GetItems();
            var ax  = ((ICompositeConfigure)pts[0]).GetItems()[0] as DiagAxisParam;
            ax!.Position.Should().Be(10);
            ax.Acc.Should().Be(100);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    // ── 模拟 Demo 领域模型（精简版，关注 Replace 策略路径）──────────────────────────

    private sealed class DiagProjectRecipeConfigs : CompositeConfigureBase<DiagStation1Configs>
    {
    }

    private sealed class DiagStation1Configs : CompositeConfigureBase<DiagStation1PointsConfig>
    {
    }

    [CollectionMap(CollectionMapStrategy.Replace)]
    private sealed class DiagStation1PointsConfig : BindableCompositeConfigureBase<ICompositeConfigure>
    {
    }

    private sealed class DiagPointConfig : BindableCompositeConfigureBase<DiagAxisParam>
    {
        private int _index;
        public int Index
        {
            get => _index;
            set { _index = value; InvalidateKey(); }
        }

        protected override Guid CreateKeyIdentity() =>
            CNS.Core.Identity.IdentityGenerator.Create<DiagPointConfig>(Index);
    }

    private sealed class DiagAxisParam : ConfigureBase
    {
        private int _index;
        public int Index
        {
            get => _index;
            set { _index = value; InvalidateKey(); }
        }

        private double _position;
        public double Position { get => _position; set => SetConfigProperty(ref _position, value); }

        private double _acc;
        public double Acc { get => _acc; set => SetConfigProperty(ref _acc, value); }

        protected override Guid CreateKeyIdentity() =>
            CNS.Core.Identity.IdentityGenerator.Create<DiagAxisParam>(Index);
    }
}
