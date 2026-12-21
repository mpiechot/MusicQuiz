#nullable enable

using System;
using System.Collections.Generic;
using Musicmania.ResourceManagement.Providers;
using Musicmania.Sqlite;

namespace Musicmania.ResourceManagement
{
    /// <summary>Creates providers for resource keys and owns shared provider services.</summary>
    internal sealed class ResourceHandleFactory
    {
        private readonly Dictionary<string, Func<IResourceProvider>> providers;

        public ResourceHandleFactory(SqliteQuizStore? store)
        {
            providers = new Dictionary<string, Func<IResourceProvider>>(StringComparer.Ordinal)
            {
                [AddressablesProvider.Prefix] = () => new AddressablesProvider(),
                [ResourcesFolderProvider.Prefix] = () => new ResourcesFolderProvider(),
                [JsonResourceProvider.Prefix] = () => new JsonResourceProvider(),
            };

            if (store != null)
            {
                var local = new LocalMediaProvider(store);
                providers["media"] = () => local;
                var web = new WebResourceProvider(store);
                providers["web"] = () => web;
            }
        }

        public IResourceProvider CreateProvider(string prefix)
        {
            if (!providers.TryGetValue(prefix, out var factory))
            {
                throw new InvalidOperationException($"No resource provider is registered for '{prefix}'.");
            }

            return factory();
        }

    }
}
