using CNS.Core.Result;

namespace CNS.Core.Configuration.SystemConfig;

/// <summary>
/// 设置文件操作接口（System 层 section/key 模式）
/// </summary>
public interface ISettingsFileOperation
{
    /// <summary>读取值</summary>
    T? GetValue<T>(string section, string key, T? defaultValue = default);

    /// <summary>设置值</summary>
    void SetValue<T>(string section, string key, T value);

    /// <summary>删除键</summary>
    bool RemoveKey(string section, string key);

    /// <summary>获取节下所有键</summary>
    IReadOnlyList<string> GetKeys(string section);

    /// <summary>保存到文件</summary>
    Task<RecordResult> SaveAsync(CancellationToken ct = default);

    /// <summary>从文件加载</summary>
    Task<RecordResult> LoadAsync(CancellationToken ct = default);
}
