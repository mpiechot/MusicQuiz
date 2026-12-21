#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Musicmania.Data;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace Musicmania.ResourceManagement.Providers
{
    /// <summary>
    ///     Resolves explicitly authorized web clips with a bounded, regenerable file cache.
    /// </summary>
    internal sealed class WebResourceProvider : IResourceProvider
    {
        private const int MaxClipBytes = 8 * 1024 * 1024;
        private const long CacheBudgetBytes = 64 * 1024 * 1024;
        private readonly IQuizMediaCatalog mediaCatalog;
        private readonly SemaphoreSlim cacheWrites = new(1, 1);

        public WebResourceProvider(IQuizMediaCatalog mediaCatalog) => this.mediaCatalog = mediaCatalog;

        public static string Prefix => "web";

        /// <inheritdoc />
        public async UniTask<T> LoadAsync<T>(string key, CancellationToken token) where T : Object
        {
            if (typeof(T) != typeof(AudioClip))
            {
                throw new NotSupportedException("Web clips require an AudioClip request.");
            }

            var source = await mediaCatalog.ResolveWebClipAsync(key, token)
                ?? throw new FileNotFoundException("No authorized web clip is registered for this reference.");
            var folder = Path.Combine(Application.temporaryCachePath, "Musicmania", "Cache");
            var cachePath = Path.Combine(folder, CacheName(key, source.Version));
            if (source.AllowCache && await Task.Run(() => File.Exists(cachePath), token))
            {
                using var cached = CreateRequest(new Uri(cachePath).AbsoluteUri);
                try
                {
                    await cached.SendWebRequest().WithCancellation(token);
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
                await UniTask.Yield(PlayerLoopTiming.Update, token);
                if (request.downloadedBytes > MaxClipBytes)
                {
                    request.Abort();
                    throw new InvalidDataException("The remote clip exceeds the permitted size.");
                }
            }

            token.ThrowIfCancellationRequested();
            if (request.result != UnityWebRequest.Result.Success || request.downloadedBytes > MaxClipBytes)
            {
                throw new IOException("The authorized web clip could not be loaded.");
            }

            if (source.AllowCache)
            {
                var bytes = request.downloadHandler.data;
                await TryUpdateCacheAsync(() => SaveClip(folder, cachePath, bytes));
            }

            token.ThrowIfCancellationRequested();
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

        private static UnityWebRequest CreateRequest(string uri)
        {
            var request = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG);
            ((DownloadHandlerAudioClip)request.downloadHandler).compressed = true;
            return request;
        }

        private static string CacheName(string id, int version)
        {
            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes($"{id}:{version}"));
            return BitConverter.ToString(hash).Replace("-", string.Empty) + ".mp3";
        }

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
