using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Demo.Models.Configs;
using CNS.Core.Configuration.Mvvm;
using System.Linq;
using System.Text.Json.Serialization;

namespace CNS.Core.Configuration.Demo.Models.Recipe;

/// <summary>
/// 工站1配方容器（组合 Recipe 级别，含固定示教点与移动点位子配置）
/// <para>切换配方时：标量属性由 CopyProperties 复制，子配置由 MapCompositeItems 递归更新</para>
/// </summary>
public sealed class Station1Configs : BindableCompositeRecipeConfigureBase<IRecipeConfigure>,
    IStationRecipeConfig {

    /// <inheritdoc/>
    public override string Name => "工站1";

    /// <inheritdoc/>
    public short StationId { get; } = 1;

    private int _station1TestCount = 5;
    /// <summary>工位1测试次数</summary>
    public int Station1TestCount {
        get => _station1TestCount;
        set => SetConfigProperty(ref _station1TestCount, value);
    }

    /// <summary>固定示教点集合（Replace 策略）</summary>
    [JsonIgnore]
    public Station1PointsConfig? PointsConfig =>
        Children.OfType<Station1PointsConfig>().FirstOrDefault();

    /// <summary>移动点位集合（ByMatchKey 策略）</summary>
    [JsonIgnore]
    public MovablePointsConfig? MovablePoints =>
        Children.OfType<MovablePointsConfig>().FirstOrDefault();

    /// <summary>无参构造函数（供 JSON 反序列化创建源模板实例，子节点由 $items 反序列后经 AddItem 注入）</summary>
    public Station1Configs() : base() { }

    /// <summary>构造函数（供 DI 注入子配置，保持指针稳定）</summary>
    public Station1Configs(Station1PointsConfig pointsConfig, MovablePointsConfig movablePoints)
        : base(new IRecipeConfigure[] { pointsConfig, movablePoints }) { }
}

