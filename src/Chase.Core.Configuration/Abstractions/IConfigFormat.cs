using Chase.Core.Configuration.Models;
using Chase.Core.Result;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>格式转换器</summary>
public interface IConfigFormatConverter
{
    /// <summary>格式名称</summary>
    string Format { get; }

    /// <summary>导出</summary>
    Task<RecordResult<byte[]>> ExportAsync(IReadOnlyList<IConfigure> sections, ConfigFormatOptions? options = null, CancellationToken ct = default);

    /// <summary>导入</summary>
    Task<RecordResult<IReadOnlyList<IConfigure>>> ImportAsync(byte[] data, ConfigFormatOptions? options = null, CancellationToken ct = default);
}

/// <summary>格式注册表</summary>
public interface IConfigFormatRegistry
{
    /// <summary>获取转换器</summary>
    IConfigFormatConverter GetConverter(string format);

    /// <summary>支持的格式</summary>
    IReadOnlyList<string> SupportedFormats { get; }

    /// <summary>注册转换器</summary>
    void Register(IConfigFormatConverter converter);
}
