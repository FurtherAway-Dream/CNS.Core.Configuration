namespace CNS.Core.Configuration.Demo.Models.Enums;

/// <summary>
/// 运动类型
/// </summary>
public enum MotionType
{
    /// <summary>绝对坐标运动（目标位置为绝对坐标）</summary>
    Absolute = 0,

    /// <summary>相对坐标运动（目标位置为相对当前位置的偏移）</summary>
    Relative = 1,

    /// <summary>增量运动（每次触发移动固定增量）</summary>
    Incremental = 2
}
