using System.Text.Json.Nodes;
using Chase.Core.Result;

namespace Chase.Core.Configuration.Abstractions;

/// <summary>配置迁移器</summary>
public interface IConfigMigrator
{
    /// <summary>是否需要迁移</summary>
    bool NeedsMigration(string filePath);

    /// <summary>执行迁移</summary>
    Task<RecordResult> MigrateAsync(string filePath, CancellationToken ct = default);
}

/// <summary>迁移步骤</summary>
public interface IConfigMigrationStep
{
    /// <summary>源版本</summary>
    string FromVersion { get; }

    /// <summary>目标版本</summary>
    string ToVersion { get; }

    /// <summary>在 JsonObject 层面执行迁移</summary>
    void Migrate(JsonObject node);
}
