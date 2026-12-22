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
    public sealed class ResourceImage : Image, IDisposable
    {
        private readonly ResourceManager resources;
        private readonly Sprite fallback;
        private CancellationTokenSource? loading;
        private ResourceLease<Sprite>? loaded;
        private string? requestedKey;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ResourceImage"/> class.
        /// </summary>
        /// <param name="resources">The resource manager that loads the images.</param>
        /// <param name="fallback">The image shown while loading and when no image is available.</param>
        public ResourceImage(ResourceManager resources, Sprite fallback)
        {
            this.resources = resources;
            this.fallback = fallback;
            sprite = fallback;
            scaleMode = ScaleMode.ScaleToFit;
        }

        /// <summary>
        ///     Shows the image for a resource key and releases the previous image.
        /// </summary>
        /// <param name="key">The resource key, or null or whitespace to show the fallback image.</param>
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

        /// <inheritdoc />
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
