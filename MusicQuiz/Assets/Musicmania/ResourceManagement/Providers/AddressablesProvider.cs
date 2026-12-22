#nullable enable

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace Musicmania.ResourceManagement.Providers
{
    /// <summary>
    /// Provider for loading resources using Unity's Addressables system.
    /// </summary>
    public class AddressablesProvider : IResourceProvider
    {
        private AsyncOperationHandle? handle;

        /// <summary>
        ///     Gets the resource key prefix that selects this provider.
        /// </summary>
        public static string Prefix { get; } = "addressables";

        /// <inheritdoc />
        public async UniTask<T> LoadAsync<T>(string key, CancellationToken cancellationToken)
            where T : Object
        {
            // Resolve the key first: loading an unknown key makes Addressables log an error before the
            // caller can fall back, and a missing local clip or cover is an expected state.
            var lookup = Addressables.LoadResourceLocationsAsync(key, typeof(T));
            IResourceLocation location;
            try
            {
                await lookup.WithCancellation(cancellationToken);
                if (lookup.Status != AsyncOperationStatus.Succeeded || lookup.Result.Count == 0)
                {
                    throw new System.InvalidOperationException($"No addressable asset exists for key '{key}'.");
                }

                location = lookup.Result[0];
            }
            finally
            {
                Addressables.Release(lookup);
            }

            var operation = Addressables.LoadAssetAsync<T>(location);
            handle = operation;

            await operation.WithCancellation(cancellationToken);

            if (operation.Status != AsyncOperationStatus.Succeeded || operation.Result == null)
            {
                throw new System.InvalidOperationException(
                    $"Failed to load addressable asset with key '{key}'.", operation.OperationException);
            }

            return operation.Result;
        }

        /// <inheritdoc />
        public void Unload(Object? asset)
        {
            var operation = handle;
            handle = null;
            if (operation.HasValue && operation.Value.IsValid())
            {
                Addressables.Release(operation.Value);
            }
        }

        /// <inheritdoc />
        public void Save()
        {
            throw new System.NotImplementedException();
        }
    }
}
