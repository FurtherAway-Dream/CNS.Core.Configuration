using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Configuration.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CNS.Core.Configuration.Demo.Models.Configs {
    /// <summary>
    /// 工位1示教点设置
    /// </summary>
    [CollectionMap(CollectionMapStrategy.Replace)]
    public sealed class Station1PointsConfig : BindableCompositeRecipeConfigureBase<IPointConfig> {

        /// <inheritdoc/>
        public override string Name => "工位1示教点设置";

        /// <summary>
        /// 示教点集合
        /// </summary>
        public Station1PointsConfig() : this(Enumerable.Empty<IPointConfig>()) {
        }

        /// <summary>
        /// 示教点集合
        /// </summary>
        /// <param name="points">示教点集合</param>
        public Station1PointsConfig(IEnumerable<IPointConfig> points) : base(points) {

        }
    }
}
