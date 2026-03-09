using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;

namespace CNS.Core.Configuration.Tests.TestHelpers;

/// <summary>
/// 测试用可嵌套列表配置类（可以包含 IConfigure 类型）
/// </summary>
public sealed class TestNestedListConfigure : ListConfigureBase<IConfigure>
{
}
