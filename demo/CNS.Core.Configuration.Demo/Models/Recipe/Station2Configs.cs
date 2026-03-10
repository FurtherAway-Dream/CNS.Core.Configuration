using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Demo.Models.Configs;
using CNS.Core.Configuration.Mvvm;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace CNS.Core.Configuration.Demo.Models.Recipe {
    /// <summary>
    /// 工站2配方容器（组合 Recipe 级别，含移动点位子配置）
    /// <para>切换配方时：标量属性由 CopyProperties 复制，子配置由 MapCompositeItems 递归更新</para>
    /// </summary>
    public sealed class Station2Configs : BindableCompositeRecipeConfigureBase<IRecipeConfigure>,
        IStationRecipeConfig {

        /// <inheritdoc/>
        public override string Name => "工站2";

        /// <inheritdoc/>
        public short StationId { get; } = 2;

        private List<string>? _strList;
        /// <summary>字符列表</summary>
        public List<string>? StrList {
            get => _strList;
            set => SetConfigProperty(ref _strList, value);
        }

        /// <summary>移动点位集合（ByMatchKey 策略）</summary>
        [JsonIgnore]
        public Station2MovablePointsConfig? MovablePoints =>
            Children.OfType<Station2MovablePointsConfig>().FirstOrDefault();

        /// <summary>构造函数（供 DI 注入子配置，保持指针稳定）</summary>
        public Station2Configs(Station2MovablePointsConfig movablePoints)
            : base(new IRecipeConfigure[] { movablePoints }) { }
    }
}

