#nullable enable

using System;
using Cysharp.Threading.Tasks;
using Musicmania.ResourceManagement.Providers;
using Musicmania.Utils;
using System.Threading;


namespace Musicmania.ResourceManagement
{
    /// <summary>
    /// Represents a handle to a resource that can be loaded and unloaded.
    /// </summary>
    /// <typeparam name="T">The type of the resource to handle.</typeparam>
    public class ResourceHandle<T> : IResourceHandle where T : UnityEngine.Object
    {
        private readonly string key;
        private readonly IResourceProvider provider;
        private readonly SemaphoreSlim loadGate = new(1, 1);
        private T? resource;
        private bool disposed;

        /// <summary>
        /// Initializes a new instance of a <see cref="ResourceHandle{T}"/>.
        /// </summary>
        /// <param name="key">The key to identify the resource.</param>
        /// <param name="provider">The provider to use for loading and unloading the resource.</param>
        public ResourceHandle(string key, IResourceProvider provider)
        {
            this.key = key;
            this.provider = provider;
        }

        /// <inheritdoc />
        public int RefCount { get; private set; }

        /// <inheritdoc />
        [MemberNotNullWhen(true, nameof(resource))]
        public bool IsLoaded { get; private set; }

        /// <inheritdoc />
        public async UniTask<T> LoadAsync(CancellationToken cancellationToken)
        {
            await loadGate.WaitAsync(cancellationToken);
            try
            {
                ThrowIfDisposed();
                cancellationToken.ThrowIfCancellationRequested();

                if (IsLoaded && resource != null)
                {
                    RefCount++;
                    return resource;
                }

                try
                {
                    var loaded = await provider.LoadAsync<T>(key, cancellationToken);
                    ThrowIfDisposed();
                    cancellationToken.ThrowIfCancellationRequested();

                    resource = loaded;
                    IsLoaded = true;
                    RefCount = 1;
                    return loaded;
                }
                catch
                {
                    provider.Unload();
                    throw;
                }
            }
            finally
            {
                loadGate.Release();
            }
        }

        /// <inheritdoc />
        public void Unload()
        {
            if (!IsLoaded || --RefCount > 0)
            {
                return;
            }

            ReleaseResource();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            disposed = true;
            if (IsLoaded)
            {
                ReleaseResource();
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(ResourceHandle<T>));
            }
        }

        private void ReleaseResource()
        {
            provider.Unload();
            resource = null;
            RefCount = 0;
            IsLoaded = false;
        }
    }
}
