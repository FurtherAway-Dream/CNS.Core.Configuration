using System.Collections.Concurrent;
using System.Reflection;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Models.Attributes;
using CNS.Core.Configuration.Secs.Models;
using Microsoft.Extensions.Logging;

namespace CNS.Core.Configuration.Secs;

/// <summary>
/// SECS 参数注册表 — 扫描 [SecsParameter] 标注的属性
/// </summary>
public sealed class SecsParameterRegistry : ISecsParameterRegistry
{
    private readonly ILogger _logger;
    private readonly ConcurrentDictionary<long, SecsParameterEntry> _entries = new();

    /// <summary>
    /// 初始化 SECS 参数注册表
    /// </summary>
    public SecsParameterRegistry(ILogger<SecsParameterRegistry>? logger = null)
    {
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<SecsParameterRegistry>();
    }

    /// <inheritdoc />
    public void ScanAll(IReadOnlyList<IConfigure> sections)
    {
        _entries.Clear();

        foreach (var section in sections)
        {
            ScanSection(section);

            if (section is ICompositeConfigure composite)
            {
                foreach (var child in composite.GetItems())
                    ScanSection(child);
            }
        }

        _logger.LogInformation("SECS 参数扫描完成，共 {Count} 个参数", _entries.Count);
    }

    /// <inheritdoc />
    public IReadOnlyList<SecsParameterEntry> GetByIds(IEnumerable<long> ids)
    {
        var result = new List<SecsParameterEntry>();
        foreach (var id in ids)
        {
            if (_entries.TryGetValue(id, out var entry))
                result.Add(entry);
        }
        return result;
    }

    /// <inheritdoc />
    public IReadOnlyList<SecsSetResult> SetValues(IReadOnlyList<SecsParameterValue> values)
    {
        var results = new List<SecsSetResult>();

        foreach (var val in values)
        {
            if (!_entries.TryGetValue(val.Id, out var entry))
            {
                results.Add(new SecsSetResult { Id = val.Id, Success = false, Message = "参数不存在" });
                continue;
            }

            try
            {
                if (entry.Property is { CanWrite: true })
                {
                    var converted = Convert.ChangeType(val.Value, entry.Property.PropertyType);
                    entry.Property.SetValue(entry.Section, converted);
                    results.Add(new SecsSetResult { Id = val.Id, Success = true });
                }
                else
                {
                    results.Add(new SecsSetResult { Id = val.Id, Success = false, Message = "属性只读" });
                }
            }
            catch (Exception ex)
            {
                results.Add(new SecsSetResult { Id = val.Id, Success = false, Message = ex.Message });
            }
        }

        return results;
    }

    /// <inheritdoc />
    public IReadOnlyList<SecsParameterEntry> GetAll(SecsParameterKind? kind = null)
    {
        var entries = _entries.Values.AsEnumerable();
        if (kind.HasValue)
            entries = entries.Where(e => e.Kind == kind.Value);
        return entries.ToList();
    }

    private void ScanSection(IConfigure section)
    {
        var properties = section.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var prop in properties)
        {
            var attr = prop.GetCustomAttribute<SecsParameterAttribute>();
            if (attr == null) continue;

            var entry = new SecsParameterEntry
            {
                Id = attr.Id,
                Kind = attr.Kind,
                DataType = attr.DataType,
                Unit = attr.Unit,
                PropertyName = prop.Name,
                SectionName = section.Name,
                SectionKey = section.Key,
                Property = prop,
                Section = section,
            };

            _entries[attr.Id] = entry;
        }
    }
}
