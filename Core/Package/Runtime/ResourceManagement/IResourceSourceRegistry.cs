#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Musicmania.ResourceManagement
{
    /// <summary>
    ///     Looks up file locations and authorized web sources for use by resource providers.
    /// </summary>
    public interface IResourceSourceRegistry
    {
        /// <summary>
        ///     Finds the installed file for an app-managed media reference.
        /// </summary>
        /// <param name="hash">The content hash from the resource key.</param>
        /// <param name="cancellationToken">The token that cancels the lookup.</param>
        /// <returns>The registered location, or <see langword="null"/> when the content is unregistered.</returns>
        Task<string?> ResolveLocalPathAsync(MediaContentHash hash, CancellationToken cancellationToken);

        /// <summary>
        ///     Finds the authorized source and cache policy for a web clip.
        /// </summary>
        /// <param name="id">The stable web clip identifier.</param>
        /// <param name="cancellationToken">The token that cancels the lookup.</param>
        /// <returns>The authorized location, version and cache policy, or <see langword="null"/> if unregistered.</returns>
        Task<(Uri Locator, int Version, bool AllowCache)?> ResolveWebClipAsync(Guid id, CancellationToken cancellationToken);
    }
}
