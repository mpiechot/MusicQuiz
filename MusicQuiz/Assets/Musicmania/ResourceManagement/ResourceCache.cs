#nullable enable

using System;
using System.Collections.Generic;
using Musicmania.Settings;

namespace Musicmania.ResourceManagement
{
    /// <summary>Caches one handle per resource key and requested asset type.</summary>
    internal sealed class ResourceCache : IDisposable
    {
        private readonly Dictionary<(string Prefix, string Path, Type Type), IResourceHandle> cache = new();
        private readonly ResourceHandleFactory factory;
        private bool disposed;

        public ResourceCache(ResourceSettings settings)
        {
            factory = new ResourceHandleFactory(settings);
        }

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
            factory.Dispose();
        }
    }
}
