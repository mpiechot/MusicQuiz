#nullable enable

using System;

namespace Musicmania.ResourceManagement
{
    /// <summary>Holds one acquired reference to a loaded resource.</summary>
    public sealed class ResourceLease<T> : IDisposable
        where T : UnityEngine.Object
    {
        private Action? release;

        internal ResourceLease(T asset, Action release)
        {
            Asset = asset;
            this.release = release;
        }

        /// <summary>Gets the acquired asset.</summary>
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
