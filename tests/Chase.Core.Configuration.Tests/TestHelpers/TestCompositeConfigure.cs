using Chase.Core.Configuration.Base;

namespace Chase.Core.Configuration.Tests.TestHelpers;

/// <summary>
/// 测试用组合配置类
/// </summary>
public sealed class TestCompositeConfigure : CompositeConfigureBase<TestConfigure>
{
    private int _groupId;

    public int GroupId
    {
        get => _groupId;
        set
        {
            if (_groupId != value)
            {
                _groupId = value;
                MarkDirty();
            }
        }
    }

    protected override void OnRestoreDefault(object? param)
    {
        GroupId = 0;
        base.OnRestoreDefault(param);
    }
}
