namespace CNS.Core.Configuration.Demo.Models.Base;

/// <summary>
/// 通讯参数配置（POCO，非 IConfigure）
/// <para>作为属性组合嵌入各硬件配置，由 ConfigureJsonConverter 标准反序列化</para>
/// </summary>
public sealed class CommunicationConfig
{
    /// <summary>IP 地址</summary>
    public string IpAddress { get; set; } = "192.168.1.1";

    /// <summary>端口号</summary>
    public int Port { get; set; } = 502;

    /// <summary>超时时间，单位 ms</summary>
    public int TimeoutMs { get; set; } = 3000;

    /// <summary>重试次数</summary>
    public int RetryCount { get; set; } = 3;

    /// <summary>协议类型（TCP/UDP/Serial）</summary>
    public string ProtocolType { get; set; } = "TCP";

    /// <summary>是否启用</summary>
    public bool Enabled { get; set; } = true;
}
