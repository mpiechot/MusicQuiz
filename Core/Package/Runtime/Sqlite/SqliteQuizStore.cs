#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CsSqlite;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Newtonsoft.Json;

namespace Musicmania.Sqlite
{
    /// <summary>
    ///     Maps the installed catalog and saved progress to a local SQLite database.
    /// </summary>
    public sealed partial class SqliteQuizStore : IQuizCatalog, IQuizProgressStore, IResourceSourceRegistry
    {
        private const int SchemaVersion = 2;
        private static readonly Guid DefaultProfileId = new("53ccd6df-1152-4e15-ab54-d944b41cefd6");
        private readonly string path;
        private readonly Guid profileId;
        private readonly SemaphoreSlim access = new(1, 1);
        private readonly Random random = new();
        private bool initialized;

        /// <summary>
        ///     Initializes a new instance of the <see cref="SqliteQuizStore"/> class.
        /// </summary>
        /// <param name="path">The path to the SQLite database.</param>
        /// <param name="profileId">The optional local player namespace for menu totals and saved progress.</param>
        public SqliteQuizStore(string path, Guid? profileId = null)
        {
            this.path = path;
            this.profileId = profileId ?? DefaultProfileId;
            RequireId(this.profileId);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<QuestionPackSummary>> LoadPacksAsync(CancellationToken cancellationToken) =>
            Run<IReadOnlyList<QuestionPackSummary>>(db =>
            {
                var packs = new List<QuestionPackSummary>();
                using var cmd = Command(db, SelectPackSummaries, profileId);
                using var rows = cmd.ExecuteReader();
                while (rows.Read())
                {
                    packs.Add(new QuestionPackSummary(
                        id: Guid.Parse(rows.GetString(0)),
                        name: rows.GetString(1),
                        thumbnailResourceKey: rows.GetString(2),
                        version: rows.GetInt(3),
                        questionCount: rows.GetInt(4),
                        solvedCount: rows.GetInt(5),
                        description: rows.GetString(6)));
                }

                return packs;
            }, cancellationToken);

        /// <summary>
        ///     Gets the version of a question pack in the installed catalog.
        /// </summary>
        /// <param name="packId">The stable identifier of the pack.</param>
        /// <param name="cancellationToken">The token that cancels the lookup.</param>
        /// <returns>The installed pack version, or 0 when the pack is not installed.</returns>
        public Task<int> GetInstalledPackVersionAsync(Guid packId, CancellationToken cancellationToken) =>
            Run(db => ReadPackVersion(db, packId), cancellationToken);

        /// <inheritdoc />
        public Task<IReadOnlyList<QuestionData>> LoadQuestionsAsync(Guid packId, CancellationToken cancellationToken) =>
            Run<IReadOnlyList<QuestionData>>(db => ReadQuestions(db, packId), cancellationToken);

        /// <inheritdoc />
        public Task<QuizSession> OpenAsync(Guid packId, CancellationToken cancellationToken) =>
            Run(db => Transaction(db, () =>
            {
                RequireId(packId);
                var version = ReadPackVersion(db, packId);
                if (version == 0)
                {
                    throw new InvalidOperationException("The selected question pack is not installed.");
                }

                var now = DateTimeOffset.UtcNow.ToString("O");
                Execute(db, UpsertPackProgress,
                    profileId, packId, version, now, now);
                var saved = new List<QuestionProgress>();
                using (var command = Command(db, SelectQuestionProgress, profileId, packId))
                using (var rows = command.ExecuteReader())
                {
                    while (rows.Read())
                    {
                        saved.Add(new QuestionProgress(Guid.Parse(rows.GetString(0)), rows.GetInt(1), rows.GetInt(2),
                            rows.GetString(3), (AnswerResult)rows.GetInt(4), rows.GetInt(5) != 0, rows.GetInt(6)));
                    }
                }

                var existing = new HashSet<Guid>(saved.Select(row => row.QuestionId));
                var session = new QuizSession(ReadQuestions(db, packId), random, saved);
                foreach (var question in session.Questions)
                {
                    if (!existing.Contains(question.Definition.Id))
                    {
                        InsertProgress(db, profileId, packId, question.CaptureProgress());
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();
                return session;
            }), cancellationToken);

        /// <inheritdoc />
        public Task SaveAsync(Guid packId, QuestionProgress progress) =>
            Run(db => Transaction(db, () =>
            {
                Execute(db, UpdateQuestionProgress, progress.Revision,
                    progress.Answer, (int)progress.Result, progress.Solved ? 1 : 0, progress.Hints,
                    profileId, packId, progress.QuestionId);
                if (Scalar(db, SelectChangedRowCount) != 1)
                {
                    throw new InvalidOperationException("The quiz progress no longer exists.");
                }

                return Execute(db, TouchPackProgress,
                    DateTimeOffset.UtcNow.ToString("O"), profileId, packId);
            }), CancellationToken.None);

        /// <inheritdoc />
        public Task ResetAsync(Guid packId, CancellationToken cancellationToken) =>
            Run(db => Execute(db, DeletePackProgress, profileId, packId), cancellationToken);

        /// <inheritdoc />
        /// <remarks>
        ///     Deletes the packs with their membership and every profile's progress for them; the question definitions stay
        ///     for other packs. The identifiers are remembered, so the catalog does not reinstall a removed bundled pack.
        /// </remarks>
        public Task RemovePacksAsync(IReadOnlyCollection<Guid> packIds, CancellationToken cancellationToken) =>
            Run(db => Transaction(db, () =>
            {
                var now = DateTimeOffset.UtcNow.ToString("O");
                foreach (var packId in packIds)
                {
                    RequireId(packId);
                    Execute(db, DeletePack, packId);
                    Execute(db, InsertRemovedPack, packId, now);
                }

                return packIds.Count;
            }), cancellationToken);

        /// <summary>
        ///     Gets the identifiers of the packs the player removed.
        /// </summary>
        /// <param name="cancellationToken">The token that cancels the lookup.</param>
        /// <returns>The removed pack identifiers.</returns>
        public Task<IReadOnlyCollection<Guid>> LoadRemovedPackIdsAsync(CancellationToken cancellationToken) =>
            Run(db =>
            {
                var ids = new HashSet<Guid>();
                using var command = Command(db, SelectRemovedPacks);
                using var rows = command.ExecuteReader();
                while (rows.Read())
                {
                    ids.Add(Guid.Parse(rows.GetString(0)));
                }

                return (IReadOnlyCollection<Guid>)ids;
            }, cancellationToken);

        /// <inheritdoc />
        /// <remarks>
        ///     Only forgets the removal; the caller that owns the pack content installs it again.
        /// </remarks>
        public Task<int> RestoreRemovedPacksAsync(CancellationToken cancellationToken) =>
            Run(
                db =>
                {
                    Execute(db, ClearRemovedPacks);
                    return Scalar(db, SelectChangedRowCount);
                },
                cancellationToken);

        /// <summary>
        ///     Installs a pack and its explicit membership in one transaction.
        /// </summary>
        /// <param name="pack">The question pack and its definitions.</param>
        /// <param name="token">The token that cancels the installation before commit.</param>
        /// <returns>A task that completes after the pack is installed.</returns>
        public Task InstallAsync(QuestionPack pack, CancellationToken token = default)
        {
            ValidatePack(pack);
            return Run(db => Transaction(db, () => Install(db, pack, token)), token);
        }

        /// <summary>
        ///     Reads the installed pack and its question definitions for export or editing.
        /// </summary>
        /// <param name="packId">The stable identifier of the installed pack.</param>
        /// <param name="token">The token that cancels the read.</param>
        /// <returns>The installed pack and its question definitions.</returns>
        public Task<QuestionPack> ReadPackAsync(Guid packId, CancellationToken token) =>
            Run(db =>
            {
                using var cmd = Command(db, SelectPackMetadata, packId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    throw new InvalidOperationException("The question pack does not exist.");
                }

                return new QuestionPack
                {
                    Id = Guid.Parse(reader.GetString(0)),
                    Name = reader.GetString(1),
                    Description = reader.GetString(2),
                    Author = reader.GetString(3),
                    Version = reader.GetInt(4),
                    Cover = reader.GetString(5),
                    Questions = ReadQuestions(db, packId).ToArray(),
                };
            }, token);

        /// <summary>
        ///     Installs the validated definitions and replaces pack membership without resetting saved positions.
        /// </summary>
        /// <param name="db">The connection with an active transaction.</param>
        /// <param name="pack">The validated pack.</param>
        /// <param name="token">The cancellation token checked before committing.</param>
        /// <param name="portable">Whether missing portable media references may preserve installed references.</param>
        /// <returns>The number of questions in the installed pack.</returns>
        private static int Install(SqliteConnection db, QuestionPack pack, CancellationToken token, bool portable = false)
        {
            var installed = ReadPackVersion(db, pack.Id);
            if (installed > pack.Version)
            {
                throw new InvalidOperationException("A newer version of this question pack is already installed.");
            }

            if (installed == pack.Version)
            {
                using var members = Command(db, SelectPackMembers, pack.Id);
                using var rows = members.ExecuteReader();
                var currentIds = new HashSet<Guid>();
                while (rows.Read())
                {
                    currentIds.Add(Guid.Parse(rows.GetString(0)));
                }

                if (!currentIds.SetEquals(pack.Questions.Select(question => question.Id)))
                {
                    throw new InvalidOperationException("The same pack version has different question membership.");
                }
            }

            Execute(db, UpsertPack,
                pack.Id, pack.Name, pack.Description, pack.Author, pack.Version, pack.Cover, portable ? 1 : 0);
            Execute(db, ClearPackMembers, pack.Id);
            foreach (var question in pack.Questions)
            {
                token.ThrowIfCancellationRequested();
                var hints = JsonConvert.SerializeObject(question.Tipps);
                var revision = Scalar(db, SelectQuestionRevision, question.Id);
                if (revision == question.Revision && Scalar(db, CountConflictingQuestionDefinitions, question.Id,
                    question.Solution, question.AskForExactName ? 1 : 0, (int)question.Difficulty, hints,
                    question.AudioResourceKey, portable ? 1 : 0, question.AudioResourceKey,
                    question.ImageResourceKey, portable ? 1 : 0, question.ImageResourceKey) != 0)
                {
                    throw new InvalidOperationException($"Conflicting definition for question '{question.Id}' at the same revision.");
                }

                Execute(db, UpsertQuestion,
                    question.Id, question.Revision, question.Solution, question.AskForExactName ? 1 : 0,
                    (int)question.Difficulty, hints, question.AudioResourceKey, question.ImageResourceKey, portable ? 1 : 0, portable ? 1 : 0);
                if (portable && revision == question.Revision)
                {
                    Execute(db, FillQuestionMediaReferences,
                        question.AudioResourceKey, question.ImageResourceKey, question.Id);
                }

                Execute(db, InsertPackMember, pack.Id, question.Id);
            }

            token.ThrowIfCancellationRequested();
            return pack.Questions.Length;
        }

        /// <summary>
        ///     Reads only the current members of the selected pack; saved display positions are restored separately.
        /// </summary>
        /// <param name="db">The open database connection.</param>
        /// <param name="packId">The pack identifier.</param>
        /// <returns>The current question definitions.</returns>
        private static List<QuestionData> ReadQuestions(SqliteConnection db, Guid packId)
        {
            var list = new List<QuestionData>();
            using var cmd = Command(db, SelectPackQuestions, packId);
            using var rows = cmd.ExecuteReader();
            while (rows.Read())
            {
                var question = new QuestionData(rows.GetString(0), rows.GetString(1), (QuestionDifficulty)rows.GetInt(2),
                    rows.GetInt(3) != 0, Guid.Parse(rows.GetString(4)), rows.GetInt(5), rows.GetString(6));
                question.Tipps.AddRange(JsonConvert.DeserializeObject<string[]>(rows.GetString(7)) ?? Array.Empty<string>());
                list.Add(question);
            }

            return list;
        }

        private static int ReadPackVersion(SqliteConnection db, Guid packId) =>
            Scalar(db, SelectPackVersion, packId);

        /// <summary>
        ///     Validates pack identity, revisions, difficulty and uniqueness before writing any definitions.
        /// </summary>
        /// <param name="pack">The pack to validate.</param>
        private static void ValidatePack(QuestionPack pack)
        {
            RequireId(pack.Id);
            if (pack.Version < 1 || string.IsNullOrWhiteSpace(pack.Name) || pack.Questions == null)
            {
                throw new InvalidDataException("A pack needs a name and a positive version.");
            }

            var ids = new HashSet<Guid>();
            foreach (var question in pack.Questions)
            {
                if (question == null)
                {
                    throw new InvalidDataException("Missing question definition.");
                }

                RequireId(question.Id);
                if (question.Revision < 1 || string.IsNullOrWhiteSpace(question.Solution)
                    || !Enum.IsDefined(typeof(QuestionDifficulty), question.Difficulty) || !ids.Add(question.Id))
                {
                    throw new InvalidDataException("Invalid or duplicate question in the pack.");
                }
            }
        }

        /// <summary>
        ///     Rejects an empty persisted identifier.
        /// </summary>
        /// <param name="value">The identifier to validate.</param>
        private static void RequireId(Guid value)
        {
            if (value == Guid.Empty)
            {
                throw new InvalidDataException("A stable identifier is required.");
            }
        }

        /// <summary>
        ///     Inserts the first durable position and state for a question within a package session.
        /// </summary>
        /// <param name="db">The connection with an active transaction.</param>
        /// <param name="profileId">The owning player profile.</param>
        /// <param name="packId">The selected pack.</param>
        /// <param name="item">The immutable progress snapshot.</param>
        private static void InsertProgress(SqliteConnection db, Guid profileId, Guid packId, QuestionProgress item) =>
            Execute(db, InsertQuestionProgress, profileId, packId, item.QuestionId, item.Position, item.Revision,
                item.Answer, (int)item.Result, item.Solved ? 1 : 0, item.Hints);

        /// <summary>
        ///     Commits the database operation as a unit or rolls it back; compensates newly published files if the operation fails.
        /// </summary>
        /// <typeparam name="T">The result type.</typeparam>
        /// <param name="db">The open database connection.</param>
        /// <param name="operation">The work to perform in the transaction.</param>
        /// <param name="compensate">Optional cleanup for external file changes.</param>
        /// <returns>The result after a successful commit.</returns>
        private static T Transaction<T>(SqliteConnection db, Func<T> operation, Action? compensate = null)
        {
            db.ExecuteNonQuery(BeginTransaction);
            try
            {
                var value = operation();
                db.ExecuteNonQuery(CommitTransaction);
                return value;
            }
            catch
            {
                try
                {
                    compensate?.Invoke();
                }
                finally
                {
                    db.ExecuteNonQuery(RollbackTransaction);
                }

                throw;
            }
        }

        /// <summary>
        ///     Creates the current schema for a new database and reports incompatible development databases.
        /// </summary>
        /// <param name="db">The open database connection.</param>
        private static void EnsureSchema(SqliteConnection db) => Transaction(db, () =>
        {
            var version = Scalar(db, ReadSchemaVersion);
            if (version != 0 && version != SchemaVersion)
            {
                throw new InvalidDataException("This database uses a different development schema. Select a fresh database to continue.");
            }

            if (version == 0)
            {
                foreach (var statement in SchemaDefinition.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (!string.IsNullOrWhiteSpace(statement))
                    {
                        db.ExecuteNonQuery(statement);
                    }
                }

                db.ExecuteNonQuery(WriteSchemaVersion);
            }

            db.ExecuteNonQuery(RemovedPackDefinition);
            return true;
        });

        /// <summary>
        ///     Creates a parameterized SQLite command. The caller owns its disposal.
        /// </summary>
        /// <param name="db">The open database connection.</param>
        /// <param name="sql">The SQL statement with positional placeholders.</param>
        /// <param name="arguments">The bound integer, identifier and string values.</param>
        /// <returns>The configured command.</returns>
        private static SqliteCommand Command(SqliteConnection db, string sql, params object[] arguments)
        {
            var command = db.CreateCommand(sql);
            for (var index = 0; index < arguments.Length; index++)
            {
                if (arguments[index] is int number)
                {
                    command.Parameters.Add(index + 1, number);
                }
                else if (arguments[index] is Guid id)
                {
                    command.Parameters.Add(index + 1, id.ToString("D"));
                }
                else
                {
                    command.Parameters.Add(index + 1, (string)arguments[index]);
                }
            }

            return command;
        }

        /// <summary>
        ///     Executes and disposes a parameterized command that does not return rows.
        /// </summary>
        /// <param name="db">The open database connection.</param>
        /// <param name="sql">The SQL statement.</param>
        /// <param name="arguments">The values for positional placeholders.</param>
        /// <returns>The result returned by SQLite's non-query execution.</returns>
        private static int Execute(SqliteConnection db, string sql, params object[] arguments)
        {
            using var command = Command(db, sql, arguments);
            return command.ExecuteNonQuery();
        }

        /// <summary>
        ///     Reads the first integer value from a parameterized query.
        /// </summary>
        /// <param name="db">The open database connection.</param>
        /// <param name="sql">The SQL query.</param>
        /// <param name="arguments">The values for positional placeholders.</param>
        /// <returns>The first integer, or zero when no row exists.</returns>
        private static int Scalar(SqliteConnection db, string sql, params object[] arguments)
        {
            using var command = Command(db, sql, arguments);
            using var row = command.ExecuteReader();
            return row.Read() ? row.GetInt(0) : 0;
        }

        /// <summary>
        ///     Serializes database access per store, performs blocking I/O off the calling thread, and initializes the schema before executing an operation.
        /// </summary>
        /// <typeparam name="T">The result type.</typeparam>
        /// <param name="operation">The operation that receives the open connection.</param>
        /// <param name="token">The cancellation token for waiting or starting the operation.</param>
        /// <returns>The result of the database operation.</returns>
        private async Task<T> Run<T>(Func<SqliteConnection, T> operation, CancellationToken token)
        {
            await access.WaitAsync(token).ConfigureAwait(false);
            try
            {
                return await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();
                    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
                    using var db = new SqliteConnection(path);
                    db.Open();
                    db.ExecuteNonQuery(ConfigureBusyTimeout);
                    db.ExecuteNonQuery(EnableForeignKeys);
                    if (!initialized)
                    {
                        EnsureSchema(db);
                        initialized = true;
                    }

                    return operation(db);
                }, token).ConfigureAwait(false);
            }
            finally
            {
                access.Release();
            }
        }
    }
}
