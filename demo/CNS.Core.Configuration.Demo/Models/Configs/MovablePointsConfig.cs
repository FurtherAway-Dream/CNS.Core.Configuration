using CNS.Core.Configuration.Demo.Models.Configs;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Configuration.Mvvm;
using System.Collections.Generic;
using System.Linq;

namespace CNS.Core.Configuration.Demo.Models.Configs {
    /// <summary>
    /// 移动点位配置集合
    /// </summary>
    [CollectionMap(CollectionMapStrategy.ByMatchKey)]
    public sealed class MovablePointsConfig : BindableCompositeRecipeConfigureBase<IPointConfig> {

        /// <inheritdoc/>
        public override string Name => "示教点设置";

        /// <summary>
        /// 示教点集合
        /// </summary>
        public MovablePointsConfig() : this(Enumerable.Empty<IPointConfig>()) {
        }

        /// <summary>
        /// 示教点集合
        /// </summary>
        /// <param name="points">示教点集合</param>
        public MovablePointsConfig(IEnumerable<IPointConfig> points) : base(points) {
        }
    }
}