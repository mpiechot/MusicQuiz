#nullable enable

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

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
            var operation = Addressables.LoadAssetAsync<T>(key);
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
