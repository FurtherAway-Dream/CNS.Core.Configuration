using Chase.Core.Result;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>配置引导器</summary>
public interface IConfigurationBootstrapper
{
    /// <summary>初始化</summary>
    Task<RecordResult> InitializeAsync(CancellationToken ct = default);

    /// <summary>关闭</summary>
    Task<RecordResult> ShutdownAsync(CancellationToken ct = default);
}
