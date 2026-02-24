using Chase.Core.Configuration.Abstractions;
using Chase.Core.Configuration.Models;

namespace Chase.Core.Configuration.Validation;

/// <summary>
/// 跨节依赖验证器
/// </summary>
public class CrossSectionValidator : ICrossSectionValidator
{
    private readonly List<Func<IReadOnlyList<IConfigure>, IReadOnlyList<ValidationResult>>> _rules = new();

    /// <summary>添加跨节验证规则</summary>
    public void AddRule(Func<IReadOnlyList<IConfigure>, IReadOnlyList<ValidationResult>> rule)
    {
        _rules.Add(rule);
    }

    /// <inheritdoc />
    public IReadOnlyList<ValidationResult> ValidateDependencies(IReadOnlyList<IConfigure> sections)
    {
        var results = new List<ValidationResult>();
        foreach (var rule in _rules)
        {
            results.AddRange(rule(sections));
        }
        return results;
    }
}
