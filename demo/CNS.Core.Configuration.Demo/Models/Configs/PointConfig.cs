using CNS.Core.Configuration.Demo.Models.Enums;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Configuration.Mvvm;
using CNS.Core.Identity;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace CNS.Core.Configuration.Demo.Models.Configs {
    /// <summary>
    /// 点位配置
    /// </summary>
    [CollectionMap(CollectionMapStrategy.ByMatchKey)]
    public sealed class PointConfig : BindableCompositeRecipeConfigureBase<AxisMovementParam>, IPointConfig {

        private int _index;
        /// <summary>
        /// 点位索引
        /// </summary>
        public int Index { get => _index; set => SetConfigProperty(ref _index, value); }

        private double _pos;
        /// <summary>
        /// 位置坐标，单位 mm
        /// </summary>
        public double Pos { get=> _pos; set=>SetConfigProperty(ref _pos,value); }


        private short _stationId;
        /// <summary>
        /// 工位索引
        /// </summary>
        [Display(Name = "工位索引"), Browsable(false), ReadOnly(true)]
        public short StationId { get => _stationId; set => SetConfigProperty(ref _stationId, value); }

        private short _masterAxisIndex = short.MinValue;
        /// <summary>
        /// 主轴索引
        /// </summary>
        /// <value>默认使用第一个轴参数索引。this.FirstOrDefault()?.Index</value>
        [Display(Name = "主轴索引", Description = "默认使用第一个轴参数索引")]
        public short MasterAxisIndex {
            get {
                if (_masterAxisIndex == short.MinValue)
                    return this.FirstOrDefault()?.Index ?? -1;
                return _masterAxisIndex;
            }
            set => SetConfigProperty(ref _masterAxisIndex, value);
        }

        private bool _enabled = true;
        /// <summary>
        /// 启用点位
        /// </summary>
        [Display(Name = "启用点位")]
        public bool Enabled { get => _enabled; set => SetConfigProperty(ref _enabled, value); }

        private int? _pauseMillisecondsTime;
        /// <summary>
        /// 点位移动到位后停顿时间(插补参数)
        /// </summary>
        /// <remarks>单位:毫秒(ms)</remarks>
        [DisplayName("点位移动到位后停顿时间"), Description("点位移动到位后停顿时间(插补参数),单位:毫秒(ms)")]
        public int? PauseMillisecondsTime { get => _pauseMillisecondsTime; set => SetConfigProperty(ref _pauseMillisecondsTime, value); }


        private int? _excessRatio;
        /// <summary>
        /// 过渡时间(插补参数)
        /// </summary>
        [DisplayName("过渡时间"), Description("过渡时间(插补参数)")]
        public int? ExcessRatio { get => _excessRatio; set => SetConfigProperty(ref _excessRatio, value); }

        private int? _toolIndex;
        /// <summary>
        /// 工具索引(插补参数)
        /// </summary>
        [DisplayName("工具索引"), Description("工具索引(插补参数)")]
        public int? ToolIndex { get => _toolIndex; set => SetConfigProperty(ref _toolIndex, value); }

        private int? _userIndex;
        /// <summary>
        /// 用户索引(插补参数)
        /// </summary>
        [DisplayName("用户索引"), Description("用户索引(插补参数)")]
        public int? UserIndex { get => _userIndex; set => SetConfigProperty(ref _userIndex, value); }

        private double _acc;
        /// <summary>
        /// 加速度
        /// </summary>
        [DisplayName("加速度")]
        public double Acc {
            get => _acc;
            set {
                if (SetConfigProperty(ref _acc, value))
                    Dec = value;
            }
        }

        private double _velocity;
        /// <summary>
        /// 常规速度
        /// </summary>
        [DisplayName("常规速度")]
        public double Velocity { get => _velocity; set => SetConfigProperty(ref _velocity, value); }

        private double _dec;
        /// <summary>
        /// 减速度
        /// </summary>
        [DisplayName("减速度")]
        public double Dec { get => _dec; set => SetConfigProperty(ref _dec, value); }

        private double _startVelocity;
        /// <summary>
        /// 起始速度
        /// </summary>
        [DisplayName("起始速度")]
        public double StartVelocity { get => _startVelocity; set => SetConfigProperty(ref _startVelocity, value); }

        private double _endVelocity;
        /// <summary>
        /// 结束速度
        /// </summary>
        [DisplayName("结束速度")]
        public double EndVelocity { get => _endVelocity; set => SetConfigProperty(ref _endVelocity, value); }

        private double _sFactor = 0.5;
        /// <summary>
        /// 运动 S-factor
        /// </summary>
        [DisplayName("运动S-factor")]
        public double SFactor { get => _sFactor; set => SetConfigProperty(ref _sFactor, value); }

        /// <inheritdoc/>
        protected override Guid CreateKeyIdentity() {
            return IdentityGenerator.Create<PointConfig>(Index);
        }

        // 引用相等：同 Index 的 PointConfig 可能分布在不同父 Composite（如 Station1PointsConfig vs MovablePointsConfig）。
        // Avalonia TreeView.SelectedItem 和 ReactiveUI RaiseAndSetIfChanged 用 Equals 判断是否变更；
        // 若使用 Key-based Equals，切换到同 Index 的不同 PointConfig 时 UI 不刷新。
        // ByMatchKey 在 MapCompositeItems 中直接用 item.Key 匹配，不依赖 Equals，此 override 不影响配方加载。
        /// <inheritdoc/>
        public override bool Equals(object? obj) => ReferenceEquals(this, obj);
        /// <inheritdoc/>
        public override int GetHashCode() =>
            System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);

        // ── 扩展属性（多类型演示）──────────────────────────────────────────

        private string _pointName = string.Empty;
        /// <summary>点位名称（string 类型演示）</summary>
        [Display(Name = "点位名称", Description = "点位的业务名称，如 取料点/放料点")]
        public string PointName { get => _pointName; set => SetConfigProperty(ref _pointName, value); }

        private MotionType _motionType = MotionType.Absolute;
        /// <summary>运动类型（enum 类型演示）</summary>
        [Display(Name = "运动类型", Description = "绝对/相对/增量坐标")]
        public MotionType MotionType { get => _motionType; set => SetConfigProperty(ref _motionType, value); }

        private float _loadWeight;
        /// <summary>负载重量，kg（float 类型演示）</summary>
        [Display(Name = "负载重量(kg)", Description = "末端执行器负载质量，影响动力学参数")]
        public float LoadWeight { get => _loadWeight; set => SetConfigProperty(ref _loadWeight, value); }

        private long _pulseEquivalent;
        /// <summary>脉冲当量，pulse/mm（long 类型演示）</summary>
        [Display(Name = "脉冲当量(pulse/mm)", Description = "每毫米对应的编码器脉冲数")]
        public long PulseEquivalent { get => _pulseEquivalent; set => SetConfigProperty(ref _pulseEquivalent, value); }
    }
}
