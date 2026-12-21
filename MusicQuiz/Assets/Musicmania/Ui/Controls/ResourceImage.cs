#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.ResourceManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Controls
{
    /// <summary>Displays a fallback immediately and holds a lease for the requested image.</summary>
    internal sealed class ResourceImage : Image, IDisposable
    {
        private readonly ResourceManager resources;
        private readonly Sprite fallback;
        private CancellationTokenSource? loading;
        private ResourceLease<Sprite>? loaded;
        private string? requestedKey;

        public ResourceImage(ResourceManager resources, Sprite fallback)
        {
            this.resources = resources;
            this.fallback = fallback;
            sprite = fallback;
            scaleMode = ScaleMode.ScaleToFit;
        }

        public void ShowImage(string? key)
        {
            if (requestedKey == key)
            {
                return;
            }

            Reset();
            requestedKey = key;
            if (!string.IsNullOrWhiteSpace(key))
            {
                LoadAsync(key!).Forget();
            }
        }

        public void Dispose() => Reset();

        private async UniTask LoadAsync(string key)
        {
            using var request = new CancellationTokenSource();
            loading = request;
            try
            {
                var acquired = await resources.GetResource<Sprite>(key).AcquireAsync(request.Token);
                if (loading != request || request.IsCancellationRequested)
                {
                    acquired.Dispose();
                    return;
                }

                loaded = acquired;
                sprite = acquired.Asset;
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Quiz artwork could not be loaded: {exception.Message}");
            }
            finally
            {
                if (loading == request)
                {
                    loading = null;
                }
            }
        }

        private void Reset()
        {
            requestedKey = null;
            var request = loading;
            loading = null;
            request?.Cancel();
            sprite = fallback;
            loaded?.Dispose();
            loaded = null;
        }
    }
}
