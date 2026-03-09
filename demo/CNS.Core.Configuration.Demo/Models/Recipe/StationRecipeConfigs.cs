using CNS.Core.Configuration.Base;

namespace CNS.Core.Configuration.Demo.Models.Recipe;

/// <summary>
/// 工站配方容器（组合 Recipe 级别，包含所有 Recipe 子配置）
/// </summary>
public sealed class StationRecipeConfigs : CompositeRecipeConfigureBase<RecipeConfigureBase>
{
    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        foreach (var child in Children)
        {
            child.RestoreDefault();
        }
    }
}
