#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Musicmania.Data
{
    /// <summary>
    ///     Resolves media registered for playback without exposing storage or import operations.
    /// </summary>
    public interface IQuizMediaCatalog
    {
        /// <summary>
        ///     Finds the installed file for an app-managed media reference.
        /// </summary>
        /// <param name="id">The stable reference from the question or pack.</param>
        /// <param name="cancellationToken">The token that cancels the lookup.</param>
        /// <returns>The installed file path, or <see langword="null"/> if the file is unavailable.</returns>
        Task<string?> ResolveMediaAsync(string id, CancellationToken cancellationToken);

        /// <summary>
        ///     Finds the authorized source and cache policy for a web clip.
        /// </summary>
        /// <param name="id">The stable web clip identifier.</param>
        /// <param name="cancellationToken">The token that cancels the lookup.</param>
        /// <returns>The authorized location, version and cache policy, or <see langword="null"/> if unregistered.</returns>
        Task<(Uri Locator, int Version, bool AllowCache)?> ResolveWebClipAsync(string id, CancellationToken cancellationToken);
    }
}
