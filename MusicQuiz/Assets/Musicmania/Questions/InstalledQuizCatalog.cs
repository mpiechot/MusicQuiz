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
    ///     Seeds the bundled question pack when missing and serves the installed catalog.
    /// </summary>
    internal sealed class InstalledQuizCatalog : IQuizCatalog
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

            if (!await database.IsPackInstalledAsync(BundledPackId, cancellationToken))
            {
                var handle = resources.GetResource<TextAsset>(BundledPackResource);
                using var lease = await handle.AcquireAsync(cancellationToken);
                var pack = QuizJson.Deserialize<QuestionPack>(lease.Asset.text);
                if (pack.Id != BundledPackId)
                {
                    throw new InvalidDataException("The bundled Games pack has the wrong identifier.");
                }

                await database.InstallAsync(pack, cancellationToken);
            }

            started = true;
        }
    }
}
