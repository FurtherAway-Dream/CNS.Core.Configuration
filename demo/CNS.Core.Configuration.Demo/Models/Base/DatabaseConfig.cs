using CNS.Core.Configuration.Abstractions;
using CNS.Core.Configuration.Base;
using CNS.Core.Configuration.Models;
using CNS.Core.Configuration.Models.Attributes;

namespace CNS.Core.Configuration.Demo.Models.Base;

/// <summary>
/// 数据库配置（Base 级别，SQLSugar 兼容）
/// </summary>
public sealed class DatabaseConfig : BaseConfigureBase, IDeviceConfig
{
    private string _dbType = "SqlServer";
    private string _connectionString = "";
    private bool _isAutoCloseConnection = true;
    private int _commandTimeoutSeconds = 30;
    private int _maxPoolSize = 100;
    private bool _enableSqlLog;

    /// <summary>数据库类型</summary>
    public string DbType
    {
        get => _dbType;
        set => SetConfigProperty(ref _dbType, value);
    }

    /// <summary>连接字符串</summary>
    [Sensitive(MaskStyle = MaskStyle.FullMask)]
    public string ConnectionString
    {
        get => _connectionString;
        set => SetConfigProperty(ref _connectionString, value);
    }

    /// <summary>是否自动关闭连接</summary>
    public bool IsAutoCloseConnection
    {
        get => _isAutoCloseConnection;
        set => SetConfigProperty(ref _isAutoCloseConnection, value);
    }

    /// <summary>命令超时时间，单位 s</summary>
    [ParameterRange(Min = 5, Max = 300, Step = 1, Unit = "s")]
    public int CommandTimeoutSeconds
    {
        get => _commandTimeoutSeconds;
        set => SetConfigProperty(ref _commandTimeoutSeconds, value);
    }

    /// <summary>最大连接池大小</summary>
    [ParameterRange(Min = 1, Max = 1000, Step = 1)]
    public int MaxPoolSize
    {
        get => _maxPoolSize;
        set => SetConfigProperty(ref _maxPoolSize, value);
    }

    /// <summary>是否启用 SQL 日志</summary>
    public bool EnableSqlLog
    {
        get => _enableSqlLog;
        set => SetConfigProperty(ref _enableSqlLog, value);
    }

    /// <inheritdoc />
    protected override void OnRestoreDefault(object? param)
    {
        DbType = "SqlServer";
        ConnectionString = "";
        IsAutoCloseConnection = true;
        CommandTimeoutSeconds = 30;
        MaxPoolSize = 100;
        EnableSqlLog = false;
    }
}
