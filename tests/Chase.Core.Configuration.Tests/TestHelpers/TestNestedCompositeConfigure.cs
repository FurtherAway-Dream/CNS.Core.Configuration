using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Base;

namespace Chase.Core.Configuration.Tests.TestHelpers;

/// <summary>
/// 测试用可嵌套组合配置类（可以包含 IConfigure 类型）
/// </summary>
public sealed class TestNestedCompositeConfigure : CompositeConfigureBase<IConfigure>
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
