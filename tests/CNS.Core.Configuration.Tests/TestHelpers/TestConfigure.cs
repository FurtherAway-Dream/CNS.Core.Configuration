using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models.Attributes;

namespace CNS.Core.Configuration.Tests.TestHelpers;

/// <summary>
/// 测试用简单配置类
/// </summary>
public sealed class TestConfigure : ConfigureBase
{
    private int _speed = 100;
    private double _temperature = 25.0;
    private string _description = string.Empty;

    /// <summary>运动速度（mm/s）</summary>
    [ParameterRange(Min = 0, Max = 1000, Unit = "mm/s")]
    public int Speed
    {
        get => _speed;
        set => SetConfigProperty(ref _speed, value);
    }

    /// <summary>温度（°C）</summary>
    [ParameterRange(Min = -40, Max = 120, Unit = "°C")]
    public double Temperature
    {
        get => _temperature;
        set => SetConfigProperty(ref _temperature, value, 0.001);
    }

    /// <summary>描述信息</summary>
    public string Description
    {
        get => _description;
        set => SetConfigProperty(ref _description, value ?? string.Empty);
    }

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        Speed = 100;
        Temperature = 25.0;
        Description = string.Empty;
    }
}
