#nullable enable

using System;
using System.Collections.Generic;

namespace Musicmania.ResourceManagement
{
    /// <summary>
    ///     Caches one handle per resource key and requested asset type.
    /// </summary>
    internal sealed class ResourceCache : IDisposable
    {
        private readonly Dictionary<(string Prefix, string Path, Type Type), IResourceHandle> cache = new();
        private readonly ResourceHandleFactory factory;
        private bool disposed;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ResourceCache"/> class.
        /// </summary>
        /// <param name="sourceRegistry">The optional registry of authorized media.</param>
        public ResourceCache(IResourceSourceRegistry? sourceRegistry)
        {
            factory = new ResourceHandleFactory(sourceRegistry);
        }

        /// <summary>
        ///     Reuses one typed handle per provider and path; acquiring and releasing assets is the handle's responsibility.
        /// </summary>
        /// <typeparam name="T">The requested Unity asset type.</typeparam>
        /// <param name="prefix">The registered provider prefix.</param>
        /// <param name="path">The provider-specific resource key.</param>
        /// <returns>The shared typed resource handle.</returns>
        public ResourceHandle<T> GetResourceHandle<T>(string prefix, string path)
            where T : UnityEngine.Object
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(ResourceCache));
            }

            var key = (prefix, path, typeof(T));
            if (cache.TryGetValue(key, out var existing))
            {
                return (ResourceHandle<T>)existing;
            }

            var handle = new ResourceHandle<T>(path, factory.CreateProvider(prefix));
            cache.Add(key, handle);
            return handle;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            foreach (var handle in cache.Values)
            {
                handle.Dispose();
            }

            cache.Clear();
        }
    }
}
