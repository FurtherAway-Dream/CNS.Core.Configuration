#if !NET5_0_OR_GREATER
// ReSharper disable once CheckNamespace
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Field
        | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
    internal sealed class RequiredMemberAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = false)]
    internal sealed class CompilerFeatureRequiredAttribute : Attribute
    {
        public CompilerFeatureRequiredAttribute(string featureName) => FeatureName = featureName;
        public string FeatureName { get; }
        public bool IsOptional { get; init; }
    }
}

// ReSharper disable once CheckNamespace
namespace System.Diagnostics.CodeAnalysis
{
    [AttributeUsage(AttributeTargets.Constructor, AllowMultiple = false, Inherited = false)]
    internal sealed class SetsRequiredMembersAttribute : Attribute { }
}
#endif

// ReSharper disable once CheckNamespace
namespace CNS.Core.Configuration
{
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// 跨目标框架的 File 异步操作帮助类
    /// </summary>
    public static class FileHelper
    {
#if NET6_0_OR_GREATER
        /// <summary>异步读取文件全部文本内容</summary>
        /// <param name="path">文件路径</param>
        /// <param name="ct">取消令牌</param>
        public static Task<string> ReadAllTextAsync(string path, CancellationToken ct = default)
            => File.ReadAllTextAsync(path, ct);

        /// <summary>异步将文本内容写入文件</summary>
        /// <param name="path">文件路径</param>
        /// <param name="contents">文本内容</param>
        /// <param name="ct">取消令牌</param>
        public static Task WriteAllTextAsync(string path, string contents, CancellationToken ct = default)
            => File.WriteAllTextAsync(path, contents, ct);

        /// <summary>异步读取文件全部字节</summary>
        /// <param name="path">文件路径</param>
        /// <param name="ct">取消令牌</param>
        public static Task<byte[]> ReadAllBytesAsync(string path, CancellationToken ct = default)
            => File.ReadAllBytesAsync(path, ct);

        /// <summary>异步将字节数组写入文件</summary>
        /// <param name="path">文件路径</param>
        /// <param name="bytes">字节数组</param>
        /// <param name="ct">取消令牌</param>
        public static Task WriteAllBytesAsync(string path, byte[] bytes, CancellationToken ct = default)
            => File.WriteAllBytesAsync(path, bytes, ct);

        /// <summary>异步读取文件所有行</summary>
        /// <param name="path">文件路径</param>
        /// <param name="ct">取消令牌</param>
        public static Task<string[]> ReadAllLinesAsync(string path, CancellationToken ct = default)
            => File.ReadAllLinesAsync(path, ct);
#else
        /// <summary>异步读取文件全部文本内容</summary>
        /// <param name="path">文件路径</param>
        /// <param name="ct">取消令牌</param>
        public static Task<string> ReadAllTextAsync(string path, CancellationToken ct = default)
            => Task.Run(() => File.ReadAllText(path), ct);

        /// <summary>异步将文本内容写入文件</summary>
        /// <param name="path">文件路径</param>
        /// <param name="contents">文本内容</param>
        /// <param name="ct">取消令牌</param>
        public static Task WriteAllTextAsync(string path, string contents, CancellationToken ct = default)
            => Task.Run(() => File.WriteAllText(path, contents), ct);

        /// <summary>异步读取文件全部字节</summary>
        /// <param name="path">文件路径</param>
        /// <param name="ct">取消令牌</param>
        public static Task<byte[]> ReadAllBytesAsync(string path, CancellationToken ct = default)
            => Task.Run(() => File.ReadAllBytes(path), ct);

        /// <summary>异步将字节数组写入文件</summary>
        /// <param name="path">文件路径</param>
        /// <param name="bytes">字节数组</param>
        /// <param name="ct">取消令牌</param>
        public static Task WriteAllBytesAsync(string path, byte[] bytes, CancellationToken ct = default)
            => Task.Run(() => File.WriteAllBytes(path, bytes), ct);

        /// <summary>异步读取文件所有行</summary>
        /// <param name="path">文件路径</param>
        /// <param name="ct">取消令牌</param>
        public static Task<string[]> ReadAllLinesAsync(string path, CancellationToken ct = default)
            => Task.Run(() => File.ReadAllLines(path), ct);
#endif
    }
}
