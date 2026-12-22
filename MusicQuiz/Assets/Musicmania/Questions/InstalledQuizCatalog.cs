#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Musicmania.Data;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Sqlite;
using UnityEngine;

namespace Musicmania
{
    /// <summary>
    ///     Installs or updates the bundled question packs and serves the installed catalog.
    /// </summary>
    public sealed class InstalledQuizCatalog : IQuizCatalog
    {
        private readonly SqliteQuizStore database;
        private readonly ResourceManager resources;
        private bool started;

        /// <summary>
        ///     Initializes a new instance of the <see cref="InstalledQuizCatalog"/> class.
        /// </summary>
        /// <param name="database">The SQLite store used to install and read packs.</param>
        /// <param name="resources">The resource manager for the bundled question data.</param>
        public InstalledQuizCatalog(SqliteQuizStore database, ResourceManager resources)
        {
            this.database = database;
            this.resources = resources;
        }

        /// <summary>
        ///     Gets the packs shipped in StreamingAssets with the identifier each file must declare.
        /// </summary>
        public static IReadOnlyList<(Guid Id, string Resource)> BundledPacks { get; } = new[]
        {
            (new Guid("d3cbf99a-c421-4840-9d6d-25e5f218667a"), "streaming-text://Games.pack.json"),
            (new Guid("7a0c3f4e-5b1d-4e8a-9c2f-1d6e8b3a4f50"), "streaming-text://Disney.pack.json"),
            (new Guid("c4e9a2b7-3f6d-4a1c-8e5b-9d2f7a6c1e83"), "streaming-text://Movies.pack.json"),
        };

        /// <inheritdoc />
        public async Task<IReadOnlyList<QuestionPackSummary>> LoadPacksAsync(CancellationToken cancellationToken)
        {
            await EnsureBundleInstalledAsync(cancellationToken);
            return await database.LoadPacksAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<QuestionData>> LoadQuestionsAsync(Guid packId, CancellationToken cancellationToken)
        {
            await EnsureBundleInstalledAsync(cancellationToken);
            return await database.LoadQuestionsAsync(packId, cancellationToken);
        }

        /// <inheritdoc />
        public Task RemovePacksAsync(IReadOnlyCollection<Guid> packIds, CancellationToken cancellationToken) =>
            database.RemovePacksAsync(packIds, cancellationToken);

        /// <inheritdoc />
        /// <remarks>
        ///     Removed bundled packs are installed again from StreamingAssets; their earlier progress is gone.
        /// </remarks>
        public async Task<int> RestoreRemovedPacksAsync(CancellationToken cancellationToken)
        {
            var restored = await database.RestoreRemovedPacksAsync(cancellationToken);
            started = false;
            await EnsureBundleInstalledAsync(cancellationToken);
            return restored;
        }

        private async Task EnsureBundleInstalledAsync(CancellationToken cancellationToken)
        {
            if (started)
            {
                return;
            }

            // Packs the player removed stay removed until they are restored in the settings.
            var removed = await database.LoadRemovedPackIdsAsync(cancellationToken);
            foreach (var (id, resource) in BundledPacks)
            {
                if (!removed.Contains(id))
                {
                    await InstallOrUpdateAsync(id, resource, cancellationToken);
                }
            }

            started = true;
        }

        /// <summary>
        ///     Installs a bundled pack when it is missing or older than the bundled version.
        /// </summary>
        /// <param name="id">The identifier the bundled file must declare.</param>
        /// <param name="resource">The resource key of the bundled pack file.</param>
        /// <param name="cancellationToken">The token that cancels loading and installation.</param>
        /// <returns>The installation operation.</returns>
        private async Task InstallOrUpdateAsync(Guid id, string resource, CancellationToken cancellationToken)
        {
            QuestionPack pack;
            var handle = resources.GetResource<TextAsset>(resource);
            using (var lease = await handle.AcquireAsync(cancellationToken))
            {
                pack = QuizJson.Deserialize<QuestionPack>(lease.Asset.text);
            }

            if (pack.Id != id)
            {
                throw new InvalidDataException($"The bundled pack '{resource}' has the wrong identifier.");
            }

            // A newer bundled version updates hints and definitions; saved positions and progress stay.
            if (await database.GetInstalledPackVersionAsync(id, cancellationToken) < pack.Version)
            {
                await database.InstallAsync(pack, cancellationToken);
            }
        }
    }
}
