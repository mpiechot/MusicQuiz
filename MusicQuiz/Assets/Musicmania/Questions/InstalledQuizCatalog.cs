#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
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
    ///     Installs or updates the bundled question pack and serves the installed catalog.
    /// </summary>
    public sealed class InstalledQuizCatalog : IQuizCatalog
    {
        private const string BundledPackResource = "streaming-text://Games.pack.json";
        private static readonly Guid BundledPackId = new("d3cbf99a-c421-4840-9d6d-25e5f218667a");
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

        private async Task EnsureBundleInstalledAsync(CancellationToken cancellationToken)
        {
            if (started)
            {
                return;
            }

            QuestionPack pack;
            var handle = resources.GetResource<TextAsset>(BundledPackResource);
            using (var lease = await handle.AcquireAsync(cancellationToken))
            {
                pack = QuizJson.Deserialize<QuestionPack>(lease.Asset.text);
            }

            if (pack.Id != BundledPackId)
            {
                throw new InvalidDataException("The bundled Games pack has the wrong identifier.");
            }

            // A newer bundled version updates hints and definitions; saved positions and progress stay.
            if (await database.GetInstalledPackVersionAsync(BundledPackId, cancellationToken) < pack.Version)
            {
                await database.InstallAsync(pack, cancellationToken);
            }

            started = true;
        }
    }
}
