using CNS.Core.Configuration.Mvvm;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CNS.Core.Configuration.Demo.Models.Configs {
    /// <summary>
    /// 移动参数
    /// </summary>
    public class MovementParameters : BindableRecipeConfigureBase {
        private double _position;
        /// <summary>
        /// 目标位置
        /// </summary>
        [Display(Name = "目标位置")]
        public double Position { get => _position; set => SetConfigProperty(ref _position, Math.Round(value, 4)); }

        private double _acc;
        /// <summary>
        /// 加速度
        /// </summary>
        [Display(Name = "加速度")]
        public double Acc { get => _acc; set => SetConfigProperty(ref _acc, value); }

        private double _velocity;
        /// <summary>
        /// 常规速度
        /// </summary>
        [Display(Name = "常规速度")]
        public double Velocity { get => _velocity; set => SetConfigProperty(ref _velocity, value); }

        private double _dec;
        /// <summary>
        /// 减速度
        /// </summary>
        [Display(Name = "减速度")]
        public double Dec { get => _dec; set => SetConfigProperty(ref _dec, value); }

        private double _startVelocity;
        /// <summary>
        /// 起始速度
        /// </summary>
        [Display(Name = "起始速度")]
        public double StartVelocity { get => _startVelocity; set => SetConfigProperty(ref _startVelocity, value); }

        private double _endVelocity;
        /// <summary>
        /// 结束速度
        /// </summary>
        [Display(Name = "结束速度")]
        public double EndVelocity { get => _endVelocity; set => SetConfigProperty(ref _endVelocity, value); }

        private double _sFactor = 0.5;
        /// <summary>
        /// 运动 S-factor
        /// </summary>
        [Display(Name = "运动S-factor")]
        public double SFactor { get => _sFactor; set => SetConfigProperty(ref _sFactor, value); }
         
        private double _jerk;
        /// <summary>
        /// 加加速度 / 冲击
        /// </summary>
        [Display(Name = "加加速度 / 冲击", Description = "加速度变化的快慢,加速度决定了最终能达到的加速度有多大，而此设置决定了达到这个加速度的过程有多平缓。")]
        public double Jerk { get => _jerk; set => SetConfigProperty(ref _jerk, value); }
    }
}
