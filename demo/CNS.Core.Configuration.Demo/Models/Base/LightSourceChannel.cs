using System.ComponentModel;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Identity;

namespace CNS.Core.Configuration.Demo.Models.Base;

/// <summary>
/// 光源通道配置（Base 级别）
/// </summary>
public sealed class LightSourceChannel : BaseConfigureBase
{
    private int _channelIndex;
    private string _parentDeviceId = string.Empty;
    private int _intensity = 128;
    private int _strobeWidth = 500;
    private string _colorType = "White";
    private bool _enabled = true;

    /// <summary>
    /// 父控制器设备编号 — 与 ChannelIndex 共同构成全局唯一 Key。
    /// <para>由父 <see cref="LightControllerConfig"/> 在设置 DeviceId 或添加子项时自动传播，不应由用户手动编辑。</para>
    /// </summary>
    [Browsable(false)]   // 不在 PropertyGrid 显示
    public string ParentDeviceId
    {
        get => _parentDeviceId;
        set
        {
            // 基础设施字段：不通过 SetConfigProperty（避免触发 Undo/Redo 和 IsDirty）
            if (_parentDeviceId == value) return;
            _parentDeviceId = value ?? string.Empty;
            InvalidateKey();
        }
    }

    /// <summary>通道索引（标识通道身份，修改后 Key 自动刷新）</summary>
    [ParameterRange(Min = 0, Max = 15, Step = 1)]
    public int ChannelIndex
    {
        get => _channelIndex;
        set => SetConfigProperty(ref _channelIndex, value, InvalidateKey);
    }

    /// <summary>亮度，范围 0-255</summary>
    [ParameterRange(Min = 0, Max = 255, Step = 1)]
    public int Intensity
    {
        get => _intensity;
        set => SetConfigProperty(ref _intensity, value);
    }

    /// <summary>频闪宽度，单位 us</summary>
    [ParameterRange(Min = 100, Max = 10000, Step = 100, Unit = "us")]
    public int StrobeWidth
    {
        get => _strobeWidth;
        set => SetConfigProperty(ref _strobeWidth, value);
    }

    /// <summary>光源颜色类型</summary>
    public string ColorType
    {
        get => _colorType;
        set => SetConfigProperty(ref _colorType, value ?? "White");
    }

    /// <summary>是否启用</summary>
    public bool Enabled
    {
        get => _enabled;
        set => SetConfigProperty(ref _enabled, value);
    }

    /// <inheritdoc />
    protected override Guid CreateKeyIdentity() =>
        IdentityGenerator.Create<LightSourceChannel>($"{ParentDeviceId}:{ChannelIndex}");


    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        // ChannelIndex 是通道身份标识，不参与恢复默认
        Intensity = 128;
        StrobeWidth = 500;
        ColorType = "White";
        Enabled = true;
    }
}
