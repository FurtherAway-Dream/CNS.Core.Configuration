using Chase.Core.Configuration.Base;
using Chase.Core.Configuration.Models.Attributes;

namespace Chase.Core.Configuration.Tests.TestHelpers;

/// <summary>
/// 测试用简单配置类
/// </summary>
public sealed class TestConfigure : ConfigureBase
{
    private int _speed = 100;
    private double _temperature = 25.0;
    private string _description = string.Empty;

    [ParameterRange(Min = 0, Max = 1000, Unit = "mm/s")]
    public int Speed
    {
        get => _speed;
        set
        {
            if (_speed != value)
            {
                _speed = value;
                MarkDirty();
            }
        }
    }

    [ParameterRange(Min = -40, Max = 120, Unit = "°C")]
    public double Temperature
    {
        get => _temperature;
        set
        {
            if (Math.Abs(_temperature - value) > 0.001)
            {
                _temperature = value;
                MarkDirty();
            }
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            if (_description != value)
            {
                _description = value ?? string.Empty;
                MarkDirty();
            }
        }
    }

    protected override void OnRestoreDefault(object? param)
    {
        Speed = 100;
        Temperature = 25.0;
        Description = string.Empty;
    }
}
