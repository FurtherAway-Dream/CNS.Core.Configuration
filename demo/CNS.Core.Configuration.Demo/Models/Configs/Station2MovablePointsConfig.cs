using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Configuration.Mvvm;
using System.Collections.Generic;
using System.Linq;

namespace CNS.Core.Configuration.Demo.Models.Configs {
    /// <summary>
    /// 工站2移动点位配置集合（ByMatchKey 策略，切换配方时按 Key 匹配更新）
    /// </summary>
    [CollectionMap(CollectionMapStrategy.ByMatchKey)]
    public sealed class Station2MovablePointsConfig : BindableCompositeRecipeConfigureBase<IPointConfig> {

        /// <inheritdoc/>
        public override string Name => "工位2示教点设置";

        /// <summary>示教点集合（空初始化）</summary>
        public Station2MovablePointsConfig() : this(Enumerable.Empty<IPointConfig>()) { }

        /// <summary>示教点集合</summary>
        /// <param name="points">示教点集合</param>
        public Station2MovablePointsConfig(IEnumerable<IPointConfig> points) : base(points) { }
    }
}
