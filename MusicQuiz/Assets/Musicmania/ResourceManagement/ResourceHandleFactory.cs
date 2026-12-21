#nullable enable

using System;
using System.Collections.Generic;
using Musicmania.ResourceManagement.Providers;
using Musicmania.Data;

namespace Musicmania.ResourceManagement
{
    /// <summary>Creates providers for resource keys and owns shared provider services.</summary>
    internal sealed class ResourceHandleFactory
    {
        private readonly Dictionary<string, Func<IResourceProvider>> providers;

        public ResourceHandleFactory(IQuizMediaCatalog? mediaCatalog)
        {
            providers = new Dictionary<string, Func<IResourceProvider>>(StringComparer.Ordinal)
            {
                [AddressablesProvider.Prefix] = () => new AddressablesProvider(),
                [ResourcesFolderProvider.Prefix] = () => new ResourcesFolderProvider(),
                [JsonResourceProvider.Prefix] = () => new JsonResourceProvider(),
            };

            if (mediaCatalog != null)
            {
                var local = new LocalMediaProvider(mediaCatalog);
                providers[LocalMediaProvider.Prefix] = () => local;
                var web = new WebResourceProvider(mediaCatalog);
                providers[WebResourceProvider.Prefix] = () => web;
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
