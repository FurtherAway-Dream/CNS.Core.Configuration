using Chase.Core.Configuration.Abstractions;

namespace Chase.Core.Configuration.Format;

/// <summary>
/// 格式转换注册表
/// </summary>
public sealed class ConfigFormatRegistry : IConfigFormatRegistry
{
    private readonly Dictionary<string, IConfigFormatConverter> _converters = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public IConfigFormatConverter GetConverter(string format)
    {
        if (_converters.TryGetValue(format, out var converter))
            return converter;
        throw new NotSupportedException($"不支持的格式: {format}");
    }

    /// <inheritdoc />
    public IReadOnlyList<string> SupportedFormats => _converters.Keys.ToList();

    /// <inheritdoc />
    public void Register(IConfigFormatConverter converter)
    {
        _converters[converter.Format] = converter;
    }
}
