using System.Reflection;
using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models.Attributes;
using Chase.Core.Abstractions;
using Microsoft.Extensions.Logging;

namespace Chase.Core.Configuration.Mapping;

/// <summary>
/// 集合映射服务 — 处理 CollectionMapAttribute 标记的集合属性
/// </summary>
public sealed class CollectionMappingService
{
    private readonly ILogger _logger;
    private readonly IObjectMapper? _mapper;

    /// <summary>
    /// 初始化集合映射服务
    /// </summary>
    /// <param name="mapper">对象映射器（可选）</param>
    /// <param name="logger">日志记录器（可选）</param>
    public CollectionMappingService(IObjectMapper? mapper = null, ILogger<CollectionMappingService>? logger = null)
    {
        _mapper = mapper;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<CollectionMappingService>();
    }

    /// <summary>
    /// 将源配置的集合属性映射到目标配置
    /// </summary>
    public void MapCollections(IConfigure source, IConfigure destination)
    {
        var properties = destination.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var prop in properties)
        {
            var attr = prop.GetCustomAttribute<CollectionMapAttribute>();
            if (attr == null) continue;
            if (!prop.CanRead || !prop.CanWrite) continue;

            var sourceProp = source.GetType().GetProperty(prop.Name);
            if (sourceProp == null) continue;

            var sourceValue = sourceProp.GetValue(source);
            var destValue = prop.GetValue(destination);

            if (sourceValue == null) continue;

            try
            {
                switch (attr.Strategy)
                {
                    case CollectionMapStrategy.None:
                        break;

                    case CollectionMapStrategy.Replace:
                        if (_mapper != null)
                        {
                            _mapper.Map(sourceValue, destValue!);
                        }
                        else
                        {
                            prop.SetValue(destination, sourceValue);
                        }
                        break;

                    case CollectionMapStrategy.ByIndexIfSameCount:
                        MapByIndex(sourceValue, destValue, prop, destination, requireSameCount: true);
                        break;

                    case CollectionMapStrategy.ByIndexOrReplace:
                        MapByIndex(sourceValue, destValue, prop, destination, requireSameCount: false);
                        break;

                    case CollectionMapStrategy.ByMatchKey:
                        MapByMatchKey(sourceValue, destValue, attr.MatchKeyProperty, addNew: false);
                        break;

                    case CollectionMapStrategy.ByMatchKeyWithAdd:
                        MapByMatchKey(sourceValue, destValue, attr.MatchKeyProperty, addNew: true);
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "集合映射失败: {Property}", prop.Name);
            }
        }
    }

    private void MapByIndex(object? source, object? dest, PropertyInfo prop, IConfigure destination, bool requireSameCount)
    {
        if (source is not System.Collections.IList sourceList) return;
        if (dest is not System.Collections.IList destList) return;

        if (requireSameCount && sourceList.Count != destList.Count)
            return; // 数量不同，不映射

        if (!requireSameCount && sourceList.Count != destList.Count)
        {
            // 整体替换
            prop.SetValue(destination, source);
            return;
        }

        for (var i = 0; i < Math.Min(sourceList.Count, destList.Count); i++)
        {
            if (_mapper != null && sourceList[i] != null && destList[i] != null)
            {
                _mapper.Map(sourceList[i]!, destList[i]!);
            }
        }
    }

    private void MapByMatchKey(object? source, object? dest, string? matchKeyProperty, bool addNew)
    {
        if (source is not System.Collections.IList sourceList) return;
        if (dest is not System.Collections.IList destList) return;
        if (string.IsNullOrEmpty(matchKeyProperty)) return;

        var matched = new HashSet<int>();

        foreach (var sourceItem in sourceList)
        {
            if (sourceItem == null) continue;
            var sourceKey = GetPropertyValue(sourceItem, matchKeyProperty);
            if (sourceKey == null) continue;

            var found = false;
            for (var i = 0; i < destList.Count; i++)
            {
                if (matched.Contains(i)) continue;
                var destItem = destList[i];
                if (destItem == null) continue;

                var destKey = GetPropertyValue(destItem, matchKeyProperty);
                if (Equals(sourceKey, destKey))
                {
                    if (_mapper != null)
                        _mapper.Map(sourceItem, destItem);
                    matched.Add(i);
                    found = true;
                    break;
                }
            }

            if (!found && addNew)
            {
                destList.Add(sourceItem);
            }
        }
    }

    private static object? GetPropertyValue(object obj, string propertyName)
    {
        return obj.GetType().GetProperty(propertyName)?.GetValue(obj);
    }
}
