#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Musicmania.Data;
using Musicmania.Data.Categories;
using Musicmania.Questions;
using Musicmania.Sqlite;
using UnityEngine;
using UnityEngine.Networking;

namespace Musicmania
{
    /// <summary>
    ///     Installs the bundled questions before serving the first catalog read.
    /// </summary>
    internal sealed class InstalledQuizCatalog : IQuizCatalog
    {
        private const string BundledPackId = "games";
        private const string BundledVersionFile = "Games.pack.version.txt";
        private const string BundledPackFile = "Games.pack.json";
        private readonly SqliteQuizStore database;
        private readonly string streamingRoot;
        private readonly string persistentRoot;
        private readonly string legacyDirectory;
        private bool started;

        /// <summary>
        ///     Initializes a new instance of the <see cref="InstalledQuizCatalog"/> class.
        /// </summary>
        /// <param name="database">The SQLite store used to install and read packs.</param>
        /// <param name="streamingRoot">The bundled asset directory or platform-specific URI.</param>
        /// <param name="persistentRoot">The app-owned directory for permanent data and backups.</param>
        /// <param name="legacyDirectory">The directory containing historical progress files.</param>
        public InstalledQuizCatalog(SqliteQuizStore database, string streamingRoot, string persistentRoot, string legacyDirectory)
        {
            this.database = database;
            this.streamingRoot = streamingRoot;
            this.persistentRoot = persistentRoot;
            this.legacyDirectory = legacyDirectory;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<CategoryData>> LoadCategoriesAsync(CancellationToken cancellationToken)
        {
            if (!started)
            {
                var versionFile = await ReadBundledFileAsync(BundledVersionFile, cancellationToken);
                if (!int.TryParse(versionFile.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var version) || version < 1)
                {
                    throw new InvalidDataException("The bundled pack version is invalid.");
                }

                if (!await database.IsBuiltInCurrentAsync(BundledPackId, version, cancellationToken))
                {
                    var json = await ReadBundledFileAsync(BundledPackFile, cancellationToken);
                    var pack = QuizJson.Deserialize<QuestionPack>(json);
                    if (pack.Id != BundledPackId || pack.Version != version)
                    {
                        throw new InvalidDataException("The bundled pack does not match its version file.");
                    }

                    var unmatched = await database.ImportBuiltInAsync(pack, legacyDirectory,
                        Path.Combine(persistentRoot, "LegacyBackup", "saves"), cancellationToken);
                    if (unmatched > 0)
                    {
                        Debug.LogWarning($"{unmatched} alte Fragendateien konnten nicht eindeutig zugeordnet werden. Die Sicherung liegt unter LegacyBackup.");
                    }
                }

                started = true;
            }

            return await database.LoadCategoriesAsync(cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<QuestionData>> LoadQuestionsAsync(string categoryId, CancellationToken cancellationToken) =>
            database.LoadQuestionsAsync(categoryId, cancellationToken);

        /// <summary>
        ///     Reads bundled metadata through ordinary file I/O or UnityWebRequest for URI-backed StreamingAssets.
        /// </summary>
        /// <param name="fileName">The bundled metadata file name.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>The file contents.</returns>
        private async Task<string> ReadBundledFileAsync(string fileName, CancellationToken token)
        {
            if (!streamingRoot.Contains("://", StringComparison.Ordinal))
            {
                return await File.ReadAllTextAsync(Path.Combine(streamingRoot, fileName), token);
            }

            using var request = UnityWebRequest.Get(streamingRoot.TrimEnd('/') + "/" + fileName);
            await request.SendWebRequest().WithCancellation(token);
            return request.downloadHandler.text;
        }
    }
}
