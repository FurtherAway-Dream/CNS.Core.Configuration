using System.Text;
using System.Xml;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Serialization;
using Chase.Core.Result;

namespace Chase.Core.Configuration.Format;

/// <summary>
/// XML 格式转换器
/// </summary>
public sealed class XmlConfigConverter : IConfigFormatConverter
{
    /// <inheritdoc />
    public string Format => "xml";

    /// <inheritdoc />
    public async Task<RecordResult<byte[]>> ExportAsync(
        IReadOnlyList<IConfigure> sections, ConfigFormatOptions? options = null, CancellationToken ct = default)
    {
        try
        {
            var settings = new XmlWriterSettings { Indent = true, Encoding = Encoding.UTF8, Async = true };
            using var ms = new MemoryStream();
            using (var writer = XmlWriter.Create(ms, settings))
            {
                await writer.WriteStartDocumentAsync().ConfigureAwait(false);
                await writer.WriteStartElementAsync(null, "Configuration", null).ConfigureAwait(false);

                foreach (var section in sections)
                {
                    await WriteSectionAsync(writer, section).ConfigureAwait(false);
                }

                await writer.WriteEndElementAsync().ConfigureAwait(false);
                await writer.WriteEndDocumentAsync().ConfigureAwait(false);
            }

            return RecordResult<byte[]>.CreateSuccess(ms.ToArray());
        }
        catch (Exception ex)
        {
            return RecordResult<byte[]>.CreateFailed(ex.Message);
        }
    }

    /// <inheritdoc />
    public Task<RecordResult<IReadOnlyList<IConfigure>>> ImportAsync(
        byte[] data, ConfigFormatOptions? options = null, CancellationToken ct = default)
    {
        // XML 导入需要类型注册表，暂返回未实现
        return Task.FromResult(RecordResult<IReadOnlyList<IConfigure>>.CreateFailed("XML 导入暂未实现"));
    }

    private static async Task WriteSectionAsync(XmlWriter writer, IConfigure section)
    {
        await writer.WriteStartElementAsync(null, "Section", null).ConfigureAwait(false);
        await writer.WriteAttributeStringAsync(null, "Type", null, section.GetType().FullName ?? section.GetType().Name).ConfigureAwait(false);
        await writer.WriteAttributeStringAsync(null, "Key", null, section.Key.ToString("N")).ConfigureAwait(false);

        var properties = PropertyCache.GetSerializableProperties(section.GetType());
        foreach (var prop in properties)
        {
            var value = prop.GetValue(section);
            if (value == null) continue;

            if (value is IConfigure childConfig)
            {
                await WriteSectionAsync(writer, childConfig).ConfigureAwait(false);
            }
            else
            {
                await writer.WriteStartElementAsync(null, prop.Name, null).ConfigureAwait(false);
                await writer.WriteStringAsync(value.ToString()).ConfigureAwait(false);
                await writer.WriteEndElementAsync().ConfigureAwait(false);
            }
        }

        if (section is ICompositeConfigure composite)
        {
            await writer.WriteStartElementAsync(null, "Items", null).ConfigureAwait(false);
            foreach (var item in composite.GetItems())
            {
                await WriteSectionAsync(writer, item).ConfigureAwait(false);
            }
            await writer.WriteEndElementAsync().ConfigureAwait(false);
        }

        await writer.WriteEndElementAsync().ConfigureAwait(false);
    }
}
