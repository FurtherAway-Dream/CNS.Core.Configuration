using CNS.Core.Identity;
using CNS.Core.Result;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json.Serialization;

namespace CNS.Core.Configuration.Demo.Models.Configs {
    /// <summary>
    /// 轴运动参数
    /// </summary>
    public class AxisMovementParam : MovementParameters {

        private bool _enabled = true;
        /// <summary>
        /// 是否启用
        /// </summary>
        [Display(Name = "是否启用")]
        public bool Enabled { get => _enabled; set => SetConfigProperty(ref _enabled, value); }

        private int? _level;
        /// <summary>
        /// 避让等级
        /// </summary>
        [Display(Name = "避让等级", Description = "默认为0")]
        public int? Level { get => _level; set => SetConfigProperty(ref _level, value); }

        private short _index;
        /// <inheritdoc/>
        [Display(Name = "轴号"), Browsable(false)]
        public short Index {
            get => _index;
            set {
                if (SetConfigProperty(ref _index, value))
                    InvalidateKey();
            }
        }

        private byte _deviceId;
        /// <inheritdoc/>
        [Display(Name = "归属板卡"), Browsable(false)]
        public byte DeviceId { get => _deviceId; set => SetConfigProperty(ref _deviceId, value); }

        private MovementSegmentParameters? _secondSegment = null;
        /// <summary>
        /// 第二段移动参数设置（不序列化，防止自引用死循环）
        /// </summary>
        [Display(Name = "第二段移动参数", Description = "第二段移动参数设置。")]
        [JsonIgnore]
        public MovementSegmentParameters? SecondSegment {
            get => _secondSegment;
            set => SetConfigProperty(ref _secondSegment, value);
        }


        /// <summary>
        /// 轴运动参数
        /// </summary>
        public AxisMovementParam() {

        }

        /// <summary>
        /// 轴运动参数
        /// </summary>
        /// <param name="index">索引</param>
        /// <param name="name">名称</param>
        public AxisMovementParam(short index, string name) {
            this.Index = index;
            this.Name = name;
        }


        /// <inheritdoc/>
        public override string ToString() {
            return Name + "常规运动参数";
        }

        /// <summary>按轴号生成唯一 Key，确保同一 PointConfig 中多轴可被 ByMatchKey 正确匹配</summary>
        protected override Guid CreateKeyIdentity() => IdentityGenerator.Create<AxisMovementParam>(Index);

        // 引用相等：同 Index 的轴（如 X=0）分布在多个 PointConfig 中，Key 值相同。
        // Avalonia TreeView.SelectedItem 和 ReactiveUI RaiseAndSetIfChanged 用 Equals 判断变更；
        // Key-based Equals 会使切换到不同 PointConfig 的同名轴时 UI 不刷新（"所有 X 轴是同一对象"）。
        // MapCompositeItems 直接用 item.Key 做 ByMatchKey 匹配，不依赖 Equals，此 override 安全。
        /// <inheritdoc/>
        public override bool Equals(object? obj) => ReferenceEquals(this, obj);
        /// <inheritdoc/>
        public override int GetHashCode() =>
            System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);

    }
}
