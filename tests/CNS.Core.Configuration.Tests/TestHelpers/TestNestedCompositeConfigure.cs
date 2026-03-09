using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;

namespace CNS.Core.Configuration.Tests.TestHelpers;

/// <summary>
/// 测试用可嵌套组合配置类（可以包含 IConfigure 类型）
/// </summary>
public sealed class TestNestedCompositeConfigure : CompositeConfigureBase<IConfigure>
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
