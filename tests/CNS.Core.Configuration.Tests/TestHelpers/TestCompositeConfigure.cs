using CNS.Core.Configuration.Base;

namespace CNS.Core.Configuration.Tests.TestHelpers;

/// <summary>
/// 测试用组合配置类
/// </summary>
public sealed class TestCompositeConfigure : CompositeConfigureBase<TestConfigure>
{
    private int _groupId;

    /// <summary>分组标识</summary>
    public int GroupId
    {
        get => _groupId;
        set => SetConfigProperty(ref _groupId, value);
    }

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        GroupId = 0;
        base.OnRestoreDefault(param);
    }
}
