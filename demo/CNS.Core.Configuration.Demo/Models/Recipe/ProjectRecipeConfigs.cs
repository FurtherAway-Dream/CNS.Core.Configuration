using CNS.Core.Configuration.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CNS.Core.Configuration.Demo.Models.Recipe {
    /// <summary>
    /// 项目配方配置
    /// </summary>
    public class ProjectRecipeConfigs:CompositeRecipeConfigureBase<IStationRecipeConfig> {
        /// <summary>
        /// 项目配方配置
        /// </summary>
        public ProjectRecipeConfigs() {
            
        }

        /// <summary>
        /// 项目配方配置
        /// </summary>
        /// <param name="configs">工位配方配置列表</param>
        public ProjectRecipeConfigs(IEnumerable<IStationRecipeConfig> configs) : base(configs) {
        }
    }
}
