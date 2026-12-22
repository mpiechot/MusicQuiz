#nullable enable

using System;

namespace Musicmania.ResourceManagement
{
    /// <summary>
    ///     Resolves resource keys into typed, cached handles.
    /// </summary>
    public sealed class ResourceManager : IDisposable
    {
        private readonly ResourceCache cache;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ResourceManager"/> class.
        /// </summary>
        /// <param name="sourceRegistry">The registered media sources used by the file and web providers.</param>
        public ResourceManager(IResourceSourceRegistry? sourceRegistry = null)
        {
            cache = new ResourceCache(sourceRegistry);
        }

        /// <summary>
        ///     Returns the handle for the resource and asset type.
        /// </summary>
        /// <typeparam name="T">The type of asset to load.</typeparam>
        /// <param name="key">The resource key in the form prefix://path.</param>
        /// <returns>The cached resource handle.</returns>
        public ResourceHandle<T> GetResource<T>(string key)
            where T : UnityEngine.Object
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("A resource key is required.", nameof(key));
            }

            var parts = key.Split(new[] { "://" }, 2, StringSplitOptions.None);
            if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
            {
                throw new ArgumentException("Use a resource key in the form prefix://path.", nameof(key));
            }

            return cache.GetResourceHandle<T>(parts[0], parts[1]);
        }

        /// <inheritdoc />
        public void Dispose() => cache.Dispose();

        /// <summary>
        ///     Checks whether a resource belongs to a source eligible for optional local audio prefetch.
        /// </summary>
        /// <param name="key">The resource key including its provider prefix.</param>
        /// <returns>Whether the key matches a prefetchable source.</returns>
        internal static bool CanPrefetchAudio(string key) =>
            key.StartsWith("media://", StringComparison.Ordinal) ||
            key.StartsWith("resources://", StringComparison.Ordinal) ||
            key.StartsWith("addressables://Assets/Music/", StringComparison.Ordinal);
    }
}
