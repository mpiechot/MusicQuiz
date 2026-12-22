#nullable enable

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Musicmania.ResourceManagement.Providers
{
    /// <summary>
    /// Provider for loading resources from the Unity Resources folder.
    /// </summary>
    public class ResourcesFolderProvider : IResourceProvider
    {
        private Object? loadedResource;

        /// <summary>
        ///     Gets the resource key prefix that selects this provider.
        /// </summary>
        public static string Prefix => "resources";

        /// <inheritdoc />
        public async UniTask<T> LoadAsync<T>(string key, CancellationToken cancellationToken)
            where T : Object
        {
            loadedResource = await Resources.LoadAsync<T>(key);

            if (loadedResource is T result)
            {
                return result;
            }

            throw new System.Exception($"Failed to load resource at '{key}' of type {typeof(T).Name}");
        }

        /// <inheritdoc />
        public void Unload(Object? asset)
        {
            if (loadedResource != null)
            {
                Resources.UnloadAsset(loadedResource);
                loadedResource = null;
            }
        }

        /// <inheritdoc />
        public void Save()
        {
            throw new System.NotImplementedException();
        }
    }
}
