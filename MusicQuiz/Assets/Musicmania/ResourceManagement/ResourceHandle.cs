#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.ResourceManagement.Providers;

namespace Musicmania.ResourceManagement
{
    /// <summary>
    ///     Shares one load among callers and releases the asset when its last lease ends.
    ///     Access occurs on Unity's main thread.
    /// </summary>
    /// <typeparam name="T">The Unity asset type.</typeparam>
    public sealed class ResourceHandle<T> : IResourceHandle
        where T : UnityEngine.Object
    {
        private readonly string key;
        private readonly IResourceProvider provider;
        private PendingLoad? pending;
        private T? resource;
        private int waiters;
        private int leases;
        private bool disposed;

        /// <summary>Initializes a new instance of the <see cref="ResourceHandle{T}"/> class.</summary>
        /// <param name="key">The provider-specific asset key.</param>
        /// <param name="provider">The provider responsible for the asset.</param>
        public ResourceHandle(string key, IResourceProvider provider)
        {
            this.key = key;
            this.provider = provider;
        }

        /// <summary>Acquires a resource until the returned lease is disposed.</summary>
        /// <param name="cancellationToken">The caller's cancellation token.</param>
        /// <returns>The caller's individual lease.</returns>
        public async UniTask<ResourceLease<T>> AcquireAsync(CancellationToken cancellationToken)
        {
            ThrowIfUnavailable(cancellationToken);
            while (pending is { IsCancellationRequested: true } abandonedLoad)
            {
                await abandonedLoad.Finished.Task.AttachExternalCancellation(cancellationToken);
                ThrowIfUnavailable(cancellationToken);
            }

            if (resource != null)
            {
                return CreateLease(resource);
            }

            waiters++;
            try
            {
                var load = pending;
                if (load == null)
                {
                    load = new PendingLoad();
                    pending = load;
                    LoadAsync(load).Forget();
                }

                await load.Completion.Task.AttachExternalCancellation(cancellationToken);
                ThrowIfUnavailable(cancellationToken);
                return CreateLease(resource ?? throw new InvalidOperationException("The resource was not loaded."));
            }
            finally
            {
                waiters--;
                ReleaseIfUnused();
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            pending?.Cancel();
            ReleaseResource();
        }

        private async UniTask LoadAsync(PendingLoad load)
        {
            T? loaded = null;
            try
            {
                loaded = await provider.LoadAsync<T>(key, load.Token);
                ThrowIfUnavailable(load.Token);
                resource = loaded;
                pending = null;
                load.Completion.TrySetResult();
            }
            catch (Exception exception)
            {
                try
                {
                    provider.Unload(loaded);
                }
                finally
                {
                    pending = null;
                    load.Completion.TrySetException(exception);
                }
            }
            finally
            {
                load.Dispose();
                load.Finished.TrySetResult();
                ReleaseIfUnused();
            }
        }

        private ResourceLease<T> CreateLease(T asset)
        {
            leases++;
            return new ResourceLease<T>(asset, ReleaseLease);
        }

        private void ReleaseLease()
        {
            leases--;
            ReleaseIfUnused();
        }

        private void ReleaseIfUnused()
        {
            if (leases == 0 && waiters == 0)
            {
                pending?.Cancel();
                ReleaseResource();
            }
        }

        private void ReleaseResource()
        {
            var loaded = resource;
            resource = null;
            if (loaded != null)
            {
                provider.Unload(loaded);
            }
        }

        private void ThrowIfUnavailable(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(ResourceHandle<T>));
            }
        }

        private sealed class PendingLoad : IDisposable
        {
            private readonly CancellationTokenSource cancellation = new();

            public CancellationToken Token => cancellation.Token;

            public bool IsCancellationRequested => cancellation.IsCancellationRequested;

            public UniTaskCompletionSource Completion { get; } = new();

            public UniTaskCompletionSource Finished { get; } = new();

            public void Cancel() => cancellation.Cancel();

            public void Dispose() => cancellation.Dispose();
        }
    }
}
