#nullable enable

using System;

namespace Musicmania.ResourceManagement
{
    /// <summary>
    ///     Holds one acquired reference to a loaded resource.
    /// </summary>
    /// <typeparam name="T">The Unity asset type.</typeparam>
    public sealed class ResourceLease<T> : IDisposable
        where T : UnityEngine.Object
    {
        private Action? release;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ResourceLease{T}"/> class.
        /// </summary>
        /// <param name="asset">The acquired asset.</param>
        /// <param name="release">The callback that returns the reference to its handle; invoked at most once.</param>
        /// <remarks>
        ///     Internal because only <see cref="ResourceHandle{T}"/> may create leases; a lease created elsewhere would bypass its reference count.
        /// </remarks>
        internal ResourceLease(T asset, Action release)
        {
            Asset = asset;
            this.release = release;
        }

        /// <summary>
        ///     Gets the acquired asset.
        /// </summary>
        public T Asset { get; }

        /// <inheritdoc />
        public void Dispose()
        {
            var callback = release;
            release = null;
            callback?.Invoke();
        }
    }
}
