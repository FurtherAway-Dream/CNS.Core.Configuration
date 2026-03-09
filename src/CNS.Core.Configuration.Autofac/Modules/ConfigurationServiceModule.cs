using Autofac;
using CNS.Core.Abstractions;
using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Audit;
using CNS.Core.Configuration.Backup;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Batch;
using CNS.Core.Configuration.Bootstrapper;
using CNS.Core.Configuration.ChangeDetection;
using CNS.Core.Configuration.Diagnostics;
using CNS.Core.Configuration.Events;
using CNS.Core.Configuration.Format;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Recipe;
using CNS.Core.Configuration.Security;
using CNS.Core.Configuration.Serialization;
using CNS.Core.Configuration.Store;
using CNS.Core.Configuration.SystemConfig;
using CNS.Core.Configuration.Validation;
using Microsoft.Extensions.Configuration;

namespace CNS.Core.Configuration.Autofac.Modules;

/// <summary>
/// 一站式核心服务注册模块 — 所有服务默认启用，消费者按需关闭
/// </summary>
public sealed class ConfigurationServiceModule : Module
{
    private readonly IConfiguration _configuration;
    private readonly ConfigurationServiceOptions _options;

    /// <summary>初始化服务模块。</summary>
    /// <param name="configuration">应用配置</param>
    /// <param name="options">服务选项（null 则全部启用）</param>
    public ConfigurationServiceModule(
        IConfiguration configuration,
        ConfigurationServiceOptions? options = null)
    {
        _configuration = configuration
            ?? throw new ArgumentNullException(nameof(configuration));
        _options = options ?? new ConfigurationServiceOptions();
    }

    /// <inheritdoc />
    protected override void Load(ContainerBuilder builder)
    {
        RegisterPathOptions(builder);
        RegisterCoreServices(builder);
    }

    private void RegisterPathOptions(ContainerBuilder builder)
    {
        var rootDir = _configuration["ConfigPaths:RootDirectory"] ?? "Config";
        var absoluteRoot = Path.IsPathRooted(rootDir)
            ? rootDir
            : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, rootDir);

        var pathOptions = new ConfigurationPathOptions { RootDirectory = absoluteRoot };
        builder.RegisterInstance(pathOptions).AsSelf().SingleInstance();
    }

    private void RegisterCoreServices(ContainerBuilder builder)
    {
        // InMemoryConfigureContainer
        builder.RegisterType<InMemoryConfigureContainer>()
            .As<IConfigureContainer>()
            .AsSelf()
            .SingleInstance();

        // ConfigureSerializer
        builder.RegisterType<ConfigureSerializer>().AsSelf().SingleInstance();

        if (_options.EnableSystemConfig)
        {
            builder.Register(c =>
            {
                var opts = c.Resolve<ConfigurationPathOptions>();
                return new JsonFileOperation(
                    Path.Combine(opts.SystemPath, "system.json"));
            }).As<ISettingsFileOperation>().AsSelf().SingleInstance();
        }

        if (_options.EnableChangeDetection)
        {
            builder.RegisterType<CompareNetObjectsChangeDetector>()
                .As<IConfigChangeDetector>()
                .AsSelf()
                .SingleInstance();

            builder.Register(c =>
                {
                    var baseConfig = c.Resolve<IBaseConfiguration>();
                    var detector = c.Resolve<IConfigChangeDetector>();
                    return new ConfigSnapshotService(baseConfig, detector);
                }).AsSelf().SingleInstance();

            builder.Register(_ =>
                new ConfigUndoRedoService(_options.DefaultUndoRedoMaxDepth))
                .AsSelf(); // 每个 ViewModel 独立实例，避免 Base/Recipe 共享撤销历史
        }

        if (_options.EnableValidation)
        {
            builder.RegisterType<ValidationPipeline>()
                .As<IValidationPipeline>()
                .AsSelf().SingleInstance();
        }

        if (_options.EnableSecurity)
        {
            builder.RegisterType<ConfigAccessControl>()
                .AsSelf().SingleInstance();

            builder.RegisterType<ConfigLockService>()
                .AsSelf().SingleInstance();

            RegisterEncryption(builder);
        }

        if (_options.EnableEventBus)
        {
            builder.RegisterType<ConfigEventBus>()
                .AsSelf().SingleInstance();
        }

        if (_options.EnableBatchOperations)
        {
            builder.RegisterType<ConfigBatchOperations>()
                .AsSelf().SingleInstance();
        }

        if (_options.EnableDiagnostics)
        {
            builder.RegisterType<ConfigDiagnostics>()
                .AsSelf().SingleInstance();
        }

        if (_options.EnableRecipeLibrary)
        {
            builder.Register(c =>
            {
                var opts = c.Resolve<ConfigurationPathOptions>();
                var serializer = c.Resolve<ConfigureSerializer>();
                return new RecipeLibrary(opts.RecipePath, serializer);
            }).AsSelf().SingleInstance();
        }

        if (_options.EnableAuditTrail)
        {
            builder.Register(c =>
            {
                var opts = c.Resolve<ConfigurationPathOptions>();
                return new FileAuditTrailService(opts.HistoryPath);
            }).AsSelf().SingleInstance();
        }

        if (_options.EnableBackup)
        {
            builder.Register(c =>
            {
                var opts = c.Resolve<ConfigurationPathOptions>();
                return new DualPathBackupService(opts.BackupPath);
            }).As<IBackupService>().AsSelf().SingleInstance();
        }

        if (_options.EnableFormatRegistry)
        {
            builder.Register(_ =>
            {
                var registry = new ConfigFormatRegistry();
                registry.Register(new XmlConfigConverter());
                registry.Register(new CsvConfigConverter());
                registry.Register(new SecsBinaryConverter());
                return registry;
            }).AsSelf().SingleInstance();
        }

        // BaseConfiguration（设备级）
        builder.Register(c =>
        {
            var opts = c.Resolve<ConfigurationPathOptions>();
            var serializer = c.Resolve<ConfigureSerializer>();
            var mapper = c.ResolveOptional<IObjectMapper>();
            return CreateBaseConfiguration(
                Path.Combine(opts.BasePath, "base.json"), serializer, mapper);
        }).As<IBaseConfiguration>().SingleInstance();

        // RecipeConfiguration（产品级）
        builder.Register(c =>
        {
            var opts = c.Resolve<ConfigurationPathOptions>();
            var serializer = c.Resolve<ConfigureSerializer>();
            var mapper = c.ResolveOptional<IObjectMapper>();
            return CreateRecipeConfiguration(
                Path.Combine(opts.RecipePath, "default.json"), serializer, mapper);
        }).As<IRecipeConfiguration>().SingleInstance();

        // ConfigurationBootstrapper（三级编排）
        if (_options.EnableBootstrapper)
        {
            builder.Register(c =>
            {
                var baseConfig = c.Resolve<IBaseConfiguration>();
                var recipeConfig = c.Resolve<IRecipeConfiguration>();
                var pathOptions = c.Resolve<ConfigurationPathOptions>();
                var systemFileOp = c.ResolveOptional<ISettingsFileOperation>();
                var migrator = c.ResolveOptional<IConfigMigrator>();
                var validation = c.ResolveOptional<IValidationPipeline>();
                var backup = c.ResolveOptional<IBackupService>();
                var configureContainer = c.ResolveOptional<IConfigureContainer>();
                return new ConfigurationBootstrapper(
                    baseConfig, recipeConfig, pathOptions,
                    systemFileOp, migrator, validation, backup, configureContainer);
            }).As<IConfigurationBootstrapper>().SingleInstance();
        }
    }

    private void RegisterEncryption(ContainerBuilder builder)
    {
        var keyHex = _configuration["Encryption:KeyHex"]
            ?? "ABABABABABABABABABABABABABABABABABABABABABABABABABABABABABABABAB";
        var ivHex = _configuration["Encryption:IvHex"]
            ?? "CDCDCDCDCDCDCDCDCDCDCDCDCDCDCDCD";
        var key = HexToBytes(keyHex);
        var iv = HexToBytes(ivHex);
        builder.Register(_ => new ConfigEncryptionService(key, iv))
            .AsSelf().SingleInstance();
    }

    private static byte[] HexToBytes(string hex)
    {
#if NET5_0_OR_GREATER
        return Convert.FromHexString(hex);
#else
        var bytes = new byte[hex.Length / 2];
        for (var i = 0; i < bytes.Length; i++)
        {
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        }
        return bytes;
#endif
    }

    private static BaseConfiguration CreateBaseConfiguration(
        string filePath,
        IConfigureSerializer serializer,
        IObjectMapper? mapper)
    {
        var mapperCtor = typeof(BaseConfiguration).GetConstructor(
            [typeof(string), typeof(IConfigureSerializer), typeof(IObjectMapper), typeof(Microsoft.Extensions.Logging.ILogger<BaseConfiguration>)]);
        if (mapperCtor != null)
            return (BaseConfiguration)mapperCtor.Invoke([filePath, serializer, mapper, null!]);

        var loggerCtor = typeof(BaseConfiguration).GetConstructor(
            [typeof(string), typeof(IConfigureSerializer), typeof(Microsoft.Extensions.Logging.ILogger<BaseConfiguration>)]);
        if (loggerCtor != null)
            return (BaseConfiguration)loggerCtor.Invoke([filePath, serializer, null!]);

        return new BaseConfiguration(filePath, serializer);
    }

    private static RecipeConfiguration CreateRecipeConfiguration(
        string filePath,
        IConfigureSerializer serializer,
        IObjectMapper? mapper)
    {
        var mapperCtor = typeof(RecipeConfiguration).GetConstructor(
            [typeof(string), typeof(IConfigureSerializer), typeof(IObjectMapper), typeof(Microsoft.Extensions.Logging.ILogger<RecipeConfiguration>)]);
        if (mapperCtor != null)
            return (RecipeConfiguration)mapperCtor.Invoke([filePath, serializer, mapper, null!]);

        var loggerCtor = typeof(RecipeConfiguration).GetConstructor(
            [typeof(string), typeof(IConfigureSerializer), typeof(Microsoft.Extensions.Logging.ILogger<RecipeConfiguration>)]);
        if (loggerCtor != null)
            return (RecipeConfiguration)loggerCtor.Invoke([filePath, serializer, null!]);

        return new RecipeConfiguration(filePath, serializer);
    }
}
