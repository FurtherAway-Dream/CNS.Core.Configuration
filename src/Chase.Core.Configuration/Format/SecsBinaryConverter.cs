using System.Reflection;
using System.Text;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;
using Chase.Core.Configuration.Models.Attributes;
using Chase.Core.Configuration.Secs;
using Chase.Core.Result;

namespace Chase.Core.Configuration.Format;

/// <summary>
/// SECS 二进制格式转换器 — 利用 SecsParameterAttribute 类型映射
/// </summary>
public sealed class SecsBinaryConverter : IConfigFormatConverter
{
    /// <inheritdoc />
    public string Format => "secs-binary";

    /// <inheritdoc />
    public Task<RecordResult<byte[]>> ExportAsync(
        IReadOnlyList<IConfigure> sections, ConfigFormatOptions? options = null, CancellationToken ct = default)
    {
        try
        {
            using var ms = new MemoryStream();
            using var writer = new BinaryWriter(ms, Encoding.UTF8);

            foreach (var section in sections)
            {
                WriteSection(writer, section);
            }

            return Task.FromResult(RecordResult<byte[]>.CreateSuccess(ms.ToArray()));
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
        return Task.FromResult(RecordResult<IReadOnlyList<IConfigure>>.CreateFailed("SECS 二进制导入暂未实现"));
    }

    private static void WriteSection(BinaryWriter writer, IConfigure section)
    {
        var properties = section.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var prop in properties)
        {
            var attr = prop.GetCustomAttribute<SecsParameterAttribute>();
            if (attr == null) continue;

            var value = prop.GetValue(section);
            if (value == null) continue;

            // 写 ECID/SVID
            writer.Write(attr.Id);
            // 写数据类型
            writer.Write((byte)attr.DataType);
            // 写值
            WriteValue(writer, value, attr.DataType);
        }

        if (section is ICompositeConfigure composite)
        {
            foreach (var child in composite.GetItems())
                WriteSection(writer, child);
        }
    }

    private static void WriteValue(BinaryWriter writer, object value, SecsDataType dataType)
    {
        switch (dataType)
        {
            case SecsDataType.ASCII:
                var str = value.ToString() ?? "";
                writer.Write(str.Length);
                writer.Write(Encoding.ASCII.GetBytes(str));
                break;
            case SecsDataType.Boolean:
                writer.Write(Convert.ToBoolean(value));
                break;
            case SecsDataType.I1:
                writer.Write(Convert.ToSByte(value));
                break;
            case SecsDataType.I2:
                writer.Write(Convert.ToInt16(value));
                break;
            case SecsDataType.I4:
                writer.Write(Convert.ToInt32(value));
                break;
            case SecsDataType.I8:
                writer.Write(Convert.ToInt64(value));
                break;
            case SecsDataType.U1:
                writer.Write(Convert.ToByte(value));
                break;
            case SecsDataType.U2:
                writer.Write(Convert.ToUInt16(value));
                break;
            case SecsDataType.U4:
                writer.Write(Convert.ToUInt32(value));
                break;
            case SecsDataType.U8:
                writer.Write(Convert.ToUInt64(value));
                break;
            case SecsDataType.F4:
                writer.Write(Convert.ToSingle(value));
                break;
            case SecsDataType.F8:
                writer.Write(Convert.ToDouble(value));
                break;
            default:
                var bytes = Encoding.UTF8.GetBytes(value.ToString() ?? "");
                writer.Write(bytes.Length);
                writer.Write(bytes);
                break;
        }
    }
}
