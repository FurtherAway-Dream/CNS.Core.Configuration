using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Secs.Models;
using Chase.Core.Result;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>SECS 参数注册表</summary>
public interface ISecsParameterRegistry
{
    /// <summary>扫描所有配置节的 SECS 参数</summary>
    void ScanAll(IReadOnlyList<IConfigure> sections);

    /// <summary>按 ID 获取参数（S2F13）</summary>
    IReadOnlyList<SecsParameterEntry> GetByIds(IEnumerable<long> ids);

    /// <summary>设置参数值（S2F15）</summary>
    IReadOnlyList<SecsSetResult> SetValues(IReadOnlyList<SecsParameterValue> values);

    /// <summary>获取所有参数</summary>
    IReadOnlyList<SecsParameterEntry> GetAll(Secs.SecsParameterKind? kind = null);
}

/// <summary>SECS 配方传输抽象（S7Fx）</summary>
public interface ISecsRecipeTransfer
{
    /// <summary>上传配方</summary>
    Task<RecordResult<RecipeTransferResult>> UploadAsync(string recipeId, byte[] recipeBody, CancellationToken ct = default);

    /// <summary>下载配方</summary>
    Task<RecordResult<byte[]>> DownloadAsync(string recipeId, CancellationToken ct = default);
}
