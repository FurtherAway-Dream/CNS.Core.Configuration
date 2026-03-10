using CNS.Core.Configuration.Abstractions;

namespace CNS.Core.Configuration.Demo.Models.Recipe {
    /// <summary>
    /// 配方配置接口（工站级）
    /// </summary>
    public interface IStationRecipeConfig : IConfigure {
        /// <summary>
        /// 工位ID
        /// </summary>
        short StationId { get; }
    }
}
