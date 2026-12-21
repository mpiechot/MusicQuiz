#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CsSqlite;
using Musicmania.Questions;
using Newtonsoft.Json;

namespace Musicmania.Sqlite
{
    /// <summary>
    ///     Loads the built-in catalog and migrates legacy progress.
    /// </summary>
    public sealed partial class SqliteQuizStore
    {
        private const string BuiltInImport = "legacy-games-v1";

        /// <summary>
        ///     Checks whether the shipped version of the pack is installed and legacy migration is complete.
        /// </summary>
        /// <param name="packId">The stable identifier of the bundled pack.</param>
        /// <param name="version">The version shipped with the application.</param>
        /// <param name="token">The token that cancels the lookup.</param>
        /// <returns>Whether the catalog can use the installed pack without reading the full bundle.</returns>
        public Task<bool> IsBuiltInCurrentAsync(string packId, int version, CancellationToken token) =>
            Run(db => ReadPackVersion(db, packId) >= version && HasMigratedLegacyProgress(db), token);

        /// <summary>
        ///     Installs a newer bundled pack and migrates uniquely matched legacy scores once.
        /// </summary>
        /// <param name="pack">The bundled pack and its questions.</param>
        /// <param name="legacyDirectory">The directory containing the old JSON saves.</param>
        /// <param name="backupDirectory">The directory where original saves are copied before migration.</param>
        /// <param name="token">The token that cancels the installation before commit.</param>
        /// <returns>The number of legacy question files that could not be matched or parsed.</returns>
        public Task<int> ImportBuiltInAsync(QuestionPack pack, string legacyDirectory, string backupDirectory, CancellationToken token)
        {
            ValidatePack(pack);
            return Run(db =>
            {
                if (HasMigratedLegacyProgress(db))
                {
                    return Transaction(db, () =>
                    {
                        InstallBuiltInIfNewer(db, pack, token);
                        return 0;
                    });
                }

                var states = new List<QuestionProgress>();
                var skipped = 0;
                if (Directory.Exists(legacyDirectory))
                {
                    var originals = Directory.GetFiles(legacyDirectory, "*.json");
                    Directory.CreateDirectory(backupDirectory);
                    var byName = pack.Questions.GroupBy(question => LegacyName(question.Solution))
                        .Where(group => group.Count() == 1)
                        .ToDictionary(group => group.Key, group => group.Single(), StringComparer.Ordinal);
                    foreach (var original in originals.OrderBy(file => file, StringComparer.Ordinal))
                    {
                        token.ThrowIfCancellationRequested();
                        var copy = Path.Combine(backupDirectory, Path.GetFileName(original));
                        if (!File.Exists(copy))
                        {
                            var temporary = copy + "." + Guid.NewGuid().ToString("N") + ".tmp";
                            try
                            {
                                File.Copy(original, temporary);
                                File.Move(temporary, copy);
                            }
                            finally
                            {
                                File.Delete(temporary);
                            }
                        }

                        try
                        {
                            var old = JsonConvert.DeserializeObject<LegacyFile>(File.ReadAllText(copy));
                            if (old?.QuestionSaves == null)
                            {
                                continue;
                            }

                            var state = old.QuestionSaves.SingleOrDefault(item => item?.CategoryTags == 1);
                            var legacyTitle = Path.GetFileNameWithoutExtension(original);
                            if (state == null || state.Position < 0 || state.Position >= int.MaxValue - pack.Questions.Length
                                || !byName.TryGetValue(LegacyName(legacyTitle), out var question))
                            {
                                skipped++;
                                continue;
                            }

                            var oldDefinition = new QuestionData(legacyTitle, string.Empty, question.Difficulty, old.Exact);
                            var evaluation = new QuizSession(new[] { oldDefinition }, random).Questions[0];
                            if (!string.IsNullOrWhiteSpace(state.LastAnswer) && state.LastAnswer.Trim() != "?")
                            {
                                evaluation.SubmitAnswer(state.LastAnswer);
                            }

                            states.Add(new QuestionProgress(question.Id, state.Position + 1, question.Revision,
                                evaluation.Answer, evaluation.Result, evaluation.IsSolved, Math.Max(state.TippCount, 0)));
                        }
                        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
                        {
                            skipped++;
                        }
                    }

                    var duplicateIds = states.GroupBy(state => state.QuestionId).Where(group => group.Count() > 1)
                        .Select(group => group.Key).ToHashSet(StringComparer.Ordinal);
                    var duplicatePositions = states.GroupBy(state => state.Position).Where(group => group.Count() > 1)
                        .Select(group => group.Key).ToHashSet();
                    skipped += states.RemoveAll(state => duplicateIds.Contains(state.QuestionId) || duplicatePositions.Contains(state.Position));
                }

                return Transaction(db, () =>
                {
                    var installedVersion = InstallBuiltInIfNewer(db, pack, token);
                    if (HasMigratedLegacyProgress(db))
                    {
                        return 0;
                    }

                    if (states.Count > 0 && Scalar(db, "SELECT COUNT(*) FROM pack_progress WHERE profile_id=? AND pack_id=?",
                        localProfileId, pack.Id) == 0)
                    {
                        var now = DateTimeOffset.UtcNow.ToString("O");
                        Execute(db, @"INSERT INTO pack_progress(profile_id,pack_id,pack_version,created_at,changed_at)
                            VALUES(?,?,?,?,?)", localProfileId, pack.Id,
                            Scalar(db, "SELECT version FROM pack WHERE id=?", pack.Id), now, now);
                        foreach (var item in states)
                        {
                            if (Scalar(db, "SELECT COUNT(*) FROM member WHERE pack_id=? AND question_id=?", pack.Id, item.QuestionId) != 0)
                            {
                                InsertProgress(db, localProfileId, pack.Id, item);
                            }
                        }
                    }

                    Execute(db, "INSERT INTO import_history(id) VALUES(?)", BuiltInImport);
                    token.ThrowIfCancellationRequested();
                    return skipped;
                });
            }, token);
        }

        private static int ReadPackVersion(SqliteConnection db, string packId) =>
            Scalar(db, "SELECT version FROM pack WHERE id=?", packId);

        private static bool HasMigratedLegacyProgress(SqliteConnection db) =>
            Scalar(db, "SELECT COUNT(*) FROM import_history WHERE id=?", BuiltInImport) != 0;

        private static int InstallBuiltInIfNewer(SqliteConnection db, QuestionPack pack, CancellationToken token)
        {
            var installedVersion = ReadPackVersion(db, pack.Id);
            if (installedVersion < pack.Version)
            {
                Install(db, pack, token);
                return pack.Version;
            }

            return installedVersion;
        }

        private static string LegacyName(string name)
        {
            var key = string.Concat(name.ToLowerInvariant().Where(char.IsLetterOrDigit));
            return key switch
            {
                "anno2070" => "anno",
                "arksurvivalevolved" => "ark",
                "assassinscreed2" => "assassinscreed",
                "banjokazzooie" => "banjokazooie",
                "mariokart64" => "mariokart",
                "socomii" or "socom2" => "socom",
                "starfox64" => "starfox",
                "supermario64" => "supermario",
                _ => key,
            };
        }

        private sealed class LegacyFile
        {
            public bool Exact { get; set; }

            public LegacyState?[]? QuestionSaves { get; set; }
        }

        private sealed class LegacyState
        {
            public int CategoryTags { get; set; }

            public int Position { get; set; } = -1;

            public string? LastAnswer { get; set; }

            public int TippCount { get; set; }
        }
    }
}
