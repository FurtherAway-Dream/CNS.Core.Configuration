using System.Text;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Serialization;
using Chase.Core.Result;

namespace Chase.Core.Configuration.Format;

/// <summary>
/// CSV 格式转换器 — 展平属性为行
/// </summary>
public sealed class CsvConfigConverter : IConfigFormatConverter
{
    /// <inheritdoc />
    public string Format => "csv";

    /// <inheritdoc />
    public Task<RecordResult<byte[]>> ExportAsync(
        IReadOnlyList<IConfigure> sections, ConfigFormatOptions? options = null, CancellationToken ct = default)
    {
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("SectionName,SectionKey,PropertyName,Value,Type");

            foreach (var section in sections)
            {
                ExportSection(sb, section);

                if (section is ICompositeConfigure composite)
                {
                    foreach (var child in composite.GetItems())
                        ExportSection(sb, child);
                }
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return Task.FromResult(RecordResult<byte[]>.CreateSuccess(bytes));
        }
        catch (Exception ex)
        {
            return Task.FromResult(RecordResult<byte[]>.CreateFailed(ex.Message));
        }
    }

    /// <inheritdoc />
    public Task<RecordResult<IReadOnlyList<IConfigure>>> ImportAsync(
        byte[] data, ConfigFormatOptions? options = null, CancellationToken ct = default)
    {
        return Task.FromResult(RecordResult<IReadOnlyList<IConfigure>>.CreateFailed("CSV 导入暂未实现"));
    }

    private static void ExportSection(StringBuilder sb, IConfigure section)
    {
        var properties = PropertyCache.GetSerializableProperties(section.GetType());
        foreach (var prop in properties)
        {
            var value = prop.GetValue(section);
            if (value is IConfigure) continue; // 跳过嵌套配置

            var valueStr = EscapeCsv(value?.ToString() ?? "");
            sb.AppendLine($"{EscapeCsv(section.Name)},{section.Key:N},{EscapeCsv(prop.Name)},{valueStr},{prop.PropertyType.Name}");
        }
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
