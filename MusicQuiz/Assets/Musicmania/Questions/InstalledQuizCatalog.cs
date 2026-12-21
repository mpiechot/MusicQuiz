#nullable enable

using System;
using System.Collections.Generic;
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
    /// <summary>Loads the bundled pack and exposes the local SQLite catalog.</summary>
    internal sealed class InstalledQuizCatalog : IQuizCatalog, IQuizProgressStore
    {
        private readonly SqliteQuizStore database;
        private readonly string streamingRoot;
        private readonly string persistentRoot;
        private readonly string legacyDirectory;
        private bool started;

        public InstalledQuizCatalog(SqliteQuizStore database, string streamingRoot, string persistentRoot, string legacyDirectory)
        {
            this.database = database;
            this.streamingRoot = streamingRoot;
            this.persistentRoot = persistentRoot;
            this.legacyDirectory = legacyDirectory;
        }

        public async Task<IReadOnlyList<CategoryData>> LoadCategoriesAsync(CancellationToken cancellationToken)
        {
            if (!started)
            {
                if (!await database.IsBuiltInInstalledAsync(cancellationToken))
                {
                    var json = await ReadSeedAsync(cancellationToken);
                    var pack = QuizJson.Deserialize<QuestionPack>(json);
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

        public Task<IReadOnlyList<QuestionData>> LoadQuestionsAsync(string categoryId, CancellationToken cancellationToken) =>
            database.LoadQuestionsAsync(categoryId, cancellationToken);

        public Task<QuizSession> OpenAsync(string profileId, string packId, CancellationToken token) =>
            database.OpenAsync(profileId, packId, token);

        public Task SaveAsync(string profileId, string packId, QuestionProgress progress) =>
            database.SaveAsync(profileId, packId, progress);

        public Task ResetAsync(string profileId, string packId, CancellationToken token) =>
            database.ResetAsync(profileId, packId, token);

        private async Task<string> ReadSeedAsync(CancellationToken token)
        {
            const string fileName = "Games.pack.json";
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
