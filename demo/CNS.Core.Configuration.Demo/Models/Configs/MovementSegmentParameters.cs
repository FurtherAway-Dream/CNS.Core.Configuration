using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CNS.Core.Configuration.Demo.Models.Configs {
    /// <summary>
    /// 段落移动参数
    /// </summary>
    public class MovementSegmentParameters : MovementParameters {
        private bool _enabled = true;
        /// <summary>
        /// 是否启用
        /// </summary>
        [Display(Name = "是否启用")]
        public bool Enabled { get => _enabled; set => SetConfigProperty(ref _enabled, value); }


        private short _option = -1;
        /// <summary>
        /// 操作模式
        /// </summary>
        [Display(Name = "操作模式", Description = "低端卡不被采纳")]
        public short Option { get => _option; set => SetConfigProperty(ref _option, value); }

        private MovementSegmentParameters? _secondSegment = null;
        /// <summary>
        /// 第二段移动参数设置（不序列化，防止自引用死循环）
        /// </summary>
        [Display(Name = "第二段移动参数", Description = "第二段移动参数设置。")]
        [JsonIgnore]
        public MovementSegmentParameters? SecondSegment { get => _secondSegment; set => SetConfigProperty(ref _secondSegment, value); }


    }
}
