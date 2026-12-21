#nullable enable

using System;
using System.Collections.Generic;
using Musicmania.ResourceManagement.Providers;
using Musicmania.Settings;

namespace Musicmania.ResourceManagement
{
    /// <summary>Creates providers for resource keys and owns shared provider services.</summary>
    internal sealed class ResourceHandleFactory : IDisposable
    {
        private readonly SpotifyResourceProvider spotify;
        private readonly Dictionary<string, Func<IResourceProvider>> providers;

        public ResourceHandleFactory(ResourceSettings settings)
        {
            spotify = new SpotifyResourceProvider(settings);
            var web = new WebResourceProvider();
            providers = new Dictionary<string, Func<IResourceProvider>>(StringComparer.Ordinal)
            {
                [AddressablesProvider.Prefix] = () => new AddressablesProvider(),
                [ResourcesFolderProvider.Prefix] = () => new ResourcesFolderProvider(),
                [JsonResourceProvider.Prefix] = () => new JsonResourceProvider(),
                [SpotifyResourceProvider.Prefix] = () => spotify,
                [WebResourceProvider.Prefix] = () => web,
                ["https"] = () => web,
            };
        }

        public IResourceProvider CreateProvider(string prefix)
        {
            if (!providers.TryGetValue(prefix, out var factory))
            {
                throw new InvalidOperationException($"No resource provider is registered for '{prefix}'.");
            }

            return factory();
        }

        public void Dispose() => spotify.Dispose();
    }
}
