#nullable enable

using System;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace Musicmania.ResourceManagement.Providers
{
    /// <summary>
    ///     Loads read-only text resources bundled in Unity StreamingAssets.
    /// </summary>
    internal sealed class StreamingTextProvider : IResourceProvider
    {
        /// <summary>
        ///     Gets the resource key prefix for bundled text files.
        /// </summary>
        public static string Prefix => "streaming-text";

        /// <inheritdoc />
        public async UniTask<T> LoadAsync<T>(string key, CancellationToken cancellationToken)
            where T : Object
        {
            if (typeof(T) != typeof(TextAsset))
            {
                throw new NotSupportedException("Streaming text resources must be loaded as TextAsset.");
            }

            if (key != Path.GetFileName(key) || key is "." or "..")
            {
                throw new ArgumentException("A bundled text resource needs a file name.", nameof(key));
            }

            var root = Application.streamingAssetsPath;
            var uri = root.Contains("://", StringComparison.Ordinal)
                ? root.TrimEnd('/') + "/" + Uri.EscapeDataString(key)
                : new Uri(Path.Combine(root, key)).AbsoluteUri;
            using var request = UnityWebRequest.Get(uri);
            await request.SendWebRequest().WithCancellation(cancellationToken);
            return (T)(Object)new TextAsset(request.downloadHandler.text);
        }

        /// <inheritdoc />
        public void Unload(Object? asset)
        {
            if (asset != null)
            {
                Object.Destroy(asset);
            }
        }

        /// <inheritdoc />
        public void Save() => throw new NotSupportedException("Bundled resources are read-only.");
    }
}
