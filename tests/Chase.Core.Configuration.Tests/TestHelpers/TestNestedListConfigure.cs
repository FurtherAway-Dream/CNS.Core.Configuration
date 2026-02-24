using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Base;

namespace Chase.Core.Configuration.Tests.TestHelpers;

/// <summary>
/// 测试用可嵌套列表配置类（可以包含 IConfigure 类型）
/// </summary>
public sealed class TestNestedListConfigure : ListConfigureBase<IConfigure>
{
}
