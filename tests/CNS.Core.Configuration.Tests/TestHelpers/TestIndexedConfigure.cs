using CNS.Core.Configuration.Base;
using CNS.Core.Identity;

namespace CNS.Core.Configuration.Tests.TestHelpers;

/// <summary>
/// 测试用带索引的配置类 — 验证 CreateKeyIdentity 重写与 InvalidateKey
/// </summary>
public sealed class TestIndexedConfigure : ConfigureBase
{
    private int _index;

    /// <summary>实例索引（用于区分同类型多实例）</summary>
    public int Index
    {
        get => _index;
        set => SetConfigProperty(ref _index, value, InvalidateKey);
    }

    /// <inheritdoc />
    protected override Guid CreateKeyIdentity() => IdentityGenerator.Create<TestIndexedConfigure>(Index);
}
