#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace Musicmania.ResourceManagement.Providers
{
    /// <summary>
    ///     Resolves explicitly authorized web clips with a bounded, regenerable file cache.
    /// </summary>
    public sealed class WebResourceProvider : IResourceProvider
    {
        private const int MaxClipBytes = 8 * 1024 * 1024;
        private const long CacheBudgetBytes = 64 * 1024 * 1024;
        private readonly IResourceSourceRegistry sourceRegistry;
        private readonly SemaphoreSlim cacheWrites = new(1, 1);

        /// <summary>
        ///     Initializes a new instance of the <see cref="WebResourceProvider"/> class.
        /// </summary>
        /// <param name="sourceRegistry">The registry of authorized HTTPS media sources.</param>
        public WebResourceProvider(IResourceSourceRegistry sourceRegistry) => this.sourceRegistry = sourceRegistry;

        /// <summary>
        ///     Gets the authorized web resource key prefix.
        /// </summary>
        public static string Prefix => "web";

        /// <inheritdoc />
        public async UniTask<T> LoadAsync<T>(string key, CancellationToken cancellationToken)
            where T : Object
        {
            if (typeof(T) != typeof(AudioClip))
            {
                throw new NotSupportedException("Web clips require an AudioClip request.");
            }

            if (!Guid.TryParse(key, out var id))
            {
                throw new ArgumentException("Web audio requires a registered clip identifier.", nameof(key));
            }

            var source = await sourceRegistry.ResolveWebClipAsync(id, cancellationToken)
                ?? throw new FileNotFoundException("No authorized web clip is registered for this reference.");
            var folder = Path.Combine(Application.temporaryCachePath, "Musicmania", "Cache");
            var cachePath = Path.Combine(folder, CacheName(id, source.Version));
            if (source.AllowCache && await Task.Run(() => File.Exists(cachePath), cancellationToken))
            {
                using var cached = CreateRequest(new Uri(cachePath).AbsoluteUri);
                try
                {
                    await cached.SendWebRequest().WithCancellation(cancellationToken);
                    await TryUpdateCacheAsync(() => File.SetLastWriteTimeUtc(cachePath, DateTime.UtcNow));
                    return (T)(Object)DownloadHandlerAudioClip.GetContent(cached);
                }
                catch (UnityWebRequestException)
                {
                    await TryUpdateCacheAsync(() => File.Delete(cachePath));
                }
            }

            using var request = CreateRequest(source.Locator.AbsoluteUri);
            request.redirectLimit = 0;
            request.timeout = 20;
            var download = request.SendWebRequest();
            while (!download.isDone)
            {
                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
                if (request.downloadedBytes > MaxClipBytes)
                {
                    request.Abort();
                    throw new InvalidDataException("The remote clip exceeds the permitted size.");
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (request.result != UnityWebRequest.Result.Success || request.downloadedBytes > MaxClipBytes)
            {
                throw new IOException("The authorized web clip could not be loaded.");
            }

            if (source.AllowCache)
            {
                var bytes = request.downloadHandler.data;
                await TryUpdateCacheAsync(() => SaveClip(folder, cachePath, bytes));
            }

            cancellationToken.ThrowIfCancellationRequested();
            return (T)(Object)DownloadHandlerAudioClip.GetContent(request);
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
        public void Save() => throw new NotSupportedException();

        /// <summary>
        ///     Creates a compressed MP3 request that must be disposed by the caller.
        /// </summary>
        /// <param name="uri">The authorized remote or cached local URI.</param>
        /// <returns>The configured audio download request.</returns>
        private static UnityWebRequest CreateRequest(string uri)
        {
            var request = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG);
            ((DownloadHandlerAudioClip)request.downloadHandler).compressed = true;
            return request;
        }

        /// <summary>
        ///     Derives a filesystem-safe name from the stable clip identity and version, independent of URL.
        /// </summary>
        /// <param name="id">The registered clip identifier.</param>
        /// <param name="version">The registered clip version.</param>
        /// <returns>The filename of the cached MP3.</returns>
        private static string CacheName(Guid id, int version)
        {
            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes($"{id}:{version}"));
            return BitConverter.ToString(hash).Replace("-", string.Empty) + ".mp3";
        }

        /// <summary>
        ///     Writes through a temporary file and evicts least-recently-used clips to honor the cache budget.
        /// </summary>
        /// <param name="folder">The regenerable clip directory.</param>
        /// <param name="path">The target cache file path.</param>
        /// <param name="bytes">The downloaded MP3 contents.</param>
        private static void SaveClip(string folder, string path, byte[] bytes)
        {
            Directory.CreateDirectory(folder);
            var expected = new DirectoryInfo(folder).GetFiles("*.mp3")
                .Where(file => file.FullName != path).OrderByDescending(file => file.LastWriteTimeUtc);
            long total = bytes.Length;
            foreach (var file in expected)
            {
                if (total + file.Length > CacheBudgetBytes)
                {
                    file.Delete();
                }
                else
                {
                    total += file.Length;
                }
            }

            var temporary = path + ".tmp";
            try
            {
                File.WriteAllBytes(temporary, bytes);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                File.Move(temporary, path);
            }
            finally
            {
                File.Delete(temporary);
            }
        }

        /// <summary>
        ///     Serializes optional cache maintenance off the Unity thread; I/O failures must not stop playback.
        /// </summary>
        /// <param name="update">The cache maintenance operation.</param>
        /// <returns>The completion of the best-effort cache update.</returns>
        private async UniTask TryUpdateCacheAsync(Action update)
        {
            await cacheWrites.WaitAsync();
            try
            {
                await Task.Run(update);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("The temporary quiz clip cache is unavailable.");
            }
            finally
            {
                cacheWrites.Release();
            }
        }
    }
}
