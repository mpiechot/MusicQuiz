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
    ///     Loads app-managed audio or artwork from persistent storage.
    /// </summary>
    public sealed class LocalMediaProvider : IResourceProvider
    {
        private readonly IResourceSourceRegistry sourceRegistry;

        /// <summary>
        ///     Initializes a new instance of the <see cref="LocalMediaProvider"/> class.
        /// </summary>
        /// <param name="sourceRegistry">The registry that resolves app-owned file paths.</param>
        public LocalMediaProvider(IResourceSourceRegistry sourceRegistry) => this.sourceRegistry = sourceRegistry;

        /// <summary>
        ///     Gets the local media resource key prefix.
        /// </summary>
        public static string Prefix => "media";

        /// <inheritdoc />
        public async UniTask<T> LoadAsync<T>(string key, CancellationToken cancellationToken)
            where T : Object
        {
            if (!MediaContentHash.TryParse(key, out var hash))
            {
                throw new ArgumentException("Local media requires a SHA-256 resource key.", nameof(key));
            }

            var path = await sourceRegistry.ResolveLocalPathAsync(hash, cancellationToken);
            if (path == null)
            {
                throw new FileNotFoundException("The selected pack has no installed file for this media reference.");
            }

            var uri = new Uri(path).AbsoluteUri;
            if (typeof(T) == typeof(AudioClip))
            {
                using var request = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG);
                ((DownloadHandlerAudioClip)request.downloadHandler).compressed = true;
                await request.SendWebRequest().WithCancellation(cancellationToken);
                return (T)(Object)DownloadHandlerAudioClip.GetContent(request);
            }

            if (typeof(T) == typeof(Sprite))
            {
                using var request = UnityWebRequestTexture.GetTexture(uri, true);
                await request.SendWebRequest().WithCancellation(cancellationToken);
                var texture = DownloadHandlerTexture.GetContent(request);
                return (T)(Object)Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
            }

            throw new NotSupportedException("Local media supports clips and sprites.");
        }

        /// <inheritdoc />
        public void Unload(Object? asset)
        {
            if (asset is Sprite sprite)
            {
                Object.Destroy(sprite.texture);
            }

            if (asset != null)
            {
                Object.Destroy(asset);
            }
        }

        /// <inheritdoc />
        public void Save() => throw new NotSupportedException();
    }
}
