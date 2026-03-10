using CNS.Core.Configuration.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CNS.Core.Configuration.Demo.Models.Configs {
    /// <summary>
    /// 点位配置接口
    /// </summary>
    public interface IPointConfig:IConfigure {
        /// <summary>
        /// 点位索引
        /// </summary>
        int Index { get; }

        /// <summary>
        /// 位置坐标，单位 mm
        /// </summary>
        double Pos { get; }
    }
}
