#nullable enable

using System;
using System.Collections.Generic;
using Musicmania.ResourceManagement.Providers;

namespace Musicmania.ResourceManagement
{
    /// <summary>
    ///     Creates providers for resource keys and owns shared provider services.
    /// </summary>
    internal sealed class ResourceHandleFactory
    {
        private readonly Dictionary<string, Func<IResourceProvider>> providers;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ResourceHandleFactory"/> class.
        /// </summary>
        /// <param name="sourceRegistry">The optional catalog used to enable local and authorized web providers.</param>
        public ResourceHandleFactory(IResourceSourceRegistry? sourceRegistry)
        {
            providers = new Dictionary<string, Func<IResourceProvider>>(StringComparer.Ordinal)
            {
                [AddressablesProvider.Prefix] = () => new AddressablesProvider(),
                [ResourcesFolderProvider.Prefix] = () => new ResourcesFolderProvider(),
                [JsonResourceProvider.Prefix] = () => new JsonResourceProvider(),
                [StreamingTextProvider.Prefix] = () => new StreamingTextProvider(),
            };

            if (sourceRegistry != null)
            {
                var local = new LocalMediaProvider(sourceRegistry);
                providers[LocalMediaProvider.Prefix] = () => local;
                var web = new WebResourceProvider(sourceRegistry);
                providers[WebResourceProvider.Prefix] = () => web;
            }
        }

        /// <summary>
        ///     Resolves a provider for the prefix; stateful Addressables providers are created for each new handle.
        /// </summary>
        /// <param name="prefix">The registered provider prefix.</param>
        /// <returns>The provider for the requested resource kind.</returns>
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
