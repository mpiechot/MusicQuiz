#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CsSqlite;
using Musicmania.Data;
using Musicmania.Data.Categories;
using Musicmania.Questions;
using Newtonsoft.Json;

namespace Musicmania.Sqlite
{
    /// <summary>
    ///     Maps the installed catalog and saved progress to a local SQLite database.
    /// </summary>
    public sealed partial class SqliteQuizStore : IQuizCatalog, IQuizProgressStore, IQuizMediaCatalog
    {
        private const int SchemaVersion = 1;
        private readonly string path;
        private readonly string localProfileId;
        private readonly SemaphoreSlim access = new(1, 1);
        private readonly Random random = new();
        private bool initialized;

        /// <summary>
        ///     Initializes a new instance of the <see cref="SqliteQuizStore"/> class.
        /// </summary>
        /// <param name="path">The path to the SQLite database.</param>
        /// <param name="localProfileId">The profile used for menu totals and legacy saves.</param>
        public SqliteQuizStore(string path, string localProfileId = "local")
        {
            this.path = path;
            this.localProfileId = localProfileId;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<CategoryData>> LoadCategoriesAsync(CancellationToken cancellationToken) =>
            Run<IReadOnlyList<CategoryData>>(db =>
            {
                var packs = new List<CategoryData>();
                using var cmd = Command(db, @"
                    SELECT p.id,p.name,p.cover,p.version,COUNT(m.question_id),
                           COALESCE(SUM(q.solved),0)
                    FROM pack p LEFT JOIN member m ON m.pack_id=p.id
                    LEFT JOIN progress q ON q.pack_id=p.id AND q.question_id=m.question_id AND q.profile_id=?
                    GROUP BY p.id ORDER BY p.name,p.id", localProfileId);
                using var rows = cmd.ExecuteReader();
                while (rows.Read())
                {
                    packs.Add(new CategoryData(
                        id: rows.GetString(0),
                        name: rows.GetString(1),
                        thumbnailResourceKey: rows.GetString(2),
                        version: rows.GetInt(3),
                        questionCount: rows.GetInt(4),
                        solvedCount: rows.GetInt(5)));
                }

                return packs;
            }, cancellationToken);

        /// <inheritdoc />
        public Task<IReadOnlyList<QuestionData>> LoadQuestionsAsync(string categoryId, CancellationToken cancellationToken) =>
            Run<IReadOnlyList<QuestionData>>(db => ReadQuestions(db, categoryId), cancellationToken);

        /// <inheritdoc />
        public Task<QuizSession> OpenAsync(string profileId, string packId, CancellationToken cancellationToken) =>
            Run(db => Transaction(db, () =>
            {
                RequireId(profileId);
                RequireId(packId);
                var version = ReadPackVersion(db, packId);
                if (version == 0)
                {
                    throw new InvalidOperationException("The selected question pack is not installed.");
                }

                var now = DateTimeOffset.UtcNow.ToString("O");
                Execute(db, @"INSERT INTO pack_progress(profile_id,pack_id,pack_version,created_at,changed_at)
                    VALUES(?,?,?,?,?) ON CONFLICT(profile_id,pack_id) DO UPDATE SET pack_version=excluded.pack_version",
                    profileId, packId, version, now, now);
                var saved = new List<QuestionProgress>();
                using (var command = Command(db, @"SELECT question_id,position,revision,answer,result,solved,hints
                    FROM progress WHERE profile_id=? AND pack_id=?", profileId, packId))
                using (var rows = command.ExecuteReader())
                {
                    while (rows.Read())
                    {
                        saved.Add(new QuestionProgress(rows.GetString(0), rows.GetInt(1), rows.GetInt(2),
                            rows.GetString(3), (AnswerResult)rows.GetInt(4), rows.GetInt(5) != 0, rows.GetInt(6)));
                    }
                }

                var existing = new HashSet<string>(saved.Select(row => row.QuestionId), StringComparer.Ordinal);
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
        public Task SaveAsync(string profileId, string packId, QuestionProgress progress) =>
            Run(db => Transaction(db, () =>
            {
                Execute(db, @"UPDATE progress SET revision=?,answer=COALESCE(?,''),result=?,solved=MAX(solved,?),hints=?
                    WHERE profile_id=? AND pack_id=? AND question_id=?", progress.Revision,
                    progress.Answer, (int)progress.Result, progress.Solved ? 1 : 0, progress.Hints,
                    profileId, packId, progress.QuestionId);
                if (Scalar(db, "SELECT changes()") != 1)
                {
                    throw new InvalidOperationException("The quiz progress no longer exists.");
                }

                return Execute(db, "UPDATE pack_progress SET changed_at=? WHERE profile_id=? AND pack_id=?",
                    DateTimeOffset.UtcNow.ToString("O"), profileId, packId);
            }), CancellationToken.None);

        /// <inheritdoc />
        public Task ResetAsync(string profileId, string packId, CancellationToken cancellationToken) =>
            Run(db => Execute(db, "DELETE FROM pack_progress WHERE profile_id=? AND pack_id=?", profileId, packId), cancellationToken);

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
        public Task<QuestionPack> ReadPackAsync(string packId, CancellationToken token) =>
            Run(db =>
            {
                using var cmd = Command(db, "SELECT id,name,description,author,version,cover FROM pack WHERE id=?", packId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    throw new InvalidOperationException("The question pack does not exist.");
                }

                return new QuestionPack
                {
                    Id = reader.GetString(0),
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
                using var members = Command(db, "SELECT question_id FROM member WHERE pack_id=?", pack.Id);
                using var rows = members.ExecuteReader();
                var currentIds = new HashSet<string>(StringComparer.Ordinal);
                while (rows.Read())
                {
                    currentIds.Add(rows.GetString(0));
                }

                if (!currentIds.SetEquals(pack.Questions.Select(question => question.Id)))
                {
                    throw new InvalidOperationException("The same pack version has different question membership.");
                }
            }

            Execute(db, @"INSERT INTO pack(id,name,description,author,version,cover,source,public_allowed)
                VALUES(?,?,COALESCE(?,''),COALESCE(?,''),?,COALESCE(?,''),'local',0)
                ON CONFLICT(id) DO UPDATE SET name=excluded.name,description=excluded.description,author=excluded.author,
                version=excluded.version,
                cover=CASE WHEN ?=1 AND excluded.cover='' THEN pack.cover ELSE excluded.cover END",
                pack.Id, pack.Name, pack.Description, pack.Author, pack.Version, pack.Cover, portable ? 1 : 0);
            Execute(db, "DELETE FROM member WHERE pack_id=?", pack.Id);
            foreach (var question in pack.Questions)
            {
                token.ThrowIfCancellationRequested();
                var hints = JsonConvert.SerializeObject(question.Tipps);
                var revision = Scalar(db, "SELECT revision FROM question WHERE id=?", question.Id);
                if (revision == question.Revision && Scalar(db, @"SELECT COUNT(*) FROM question WHERE id=? AND
                    (solution<>? OR exact<>? OR difficulty<>? OR hints<>?
                     OR (audio<>COALESCE(?,'') AND (?=0 OR (audio<>'' AND COALESCE(?,'')<>'')))
                     OR (image<>COALESCE(?,'') AND (?=0 OR (image<>'' AND COALESCE(?,'')<>''))))", question.Id,
                    question.Solution, question.AskForExactName ? 1 : 0, (int)question.Difficulty, hints,
                    question.AudioResourceKey, portable ? 1 : 0, question.AudioResourceKey,
                    question.ImageResourceKey, portable ? 1 : 0, question.ImageResourceKey) != 0)
                {
                    throw new InvalidOperationException($"Conflicting definition for question '{question.Id}' at the same revision.");
                }

                Execute(db, @"INSERT INTO question(id,revision,solution,exact,difficulty,hints,audio,image)
                    VALUES(?,?,?,?,?,?,COALESCE(?,''),COALESCE(?,'')) ON CONFLICT(id) DO UPDATE SET revision=excluded.revision,
                    solution=excluded.solution,exact=excluded.exact,difficulty=excluded.difficulty,
                    hints=excluded.hints,
                    audio=CASE WHEN ?=1 AND excluded.audio='' THEN question.audio ELSE excluded.audio END,
                    image=CASE WHEN ?=1 AND excluded.image='' THEN question.image ELSE excluded.image END
                    WHERE excluded.revision>question.revision",
                    question.Id, question.Revision, question.Solution, question.AskForExactName ? 1 : 0,
                    (int)question.Difficulty, hints, question.AudioResourceKey, question.ImageResourceKey, portable ? 1 : 0, portable ? 1 : 0);
                if (portable && revision == question.Revision)
                {
                    Execute(db, @"UPDATE question SET audio=CASE WHEN audio='' THEN COALESCE(?,'') ELSE audio END,
                        image=CASE WHEN image='' THEN COALESCE(?,'') ELSE image END WHERE id=?",
                        question.AudioResourceKey, question.ImageResourceKey, question.Id);
                }

                Execute(db, "INSERT INTO member(pack_id,question_id) VALUES(?,?)", pack.Id, question.Id);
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
        private static List<QuestionData> ReadQuestions(SqliteConnection db, string packId)
        {
            var list = new List<QuestionData>();
            using var cmd = Command(db, @"SELECT q.solution,q.audio,q.difficulty,q.exact,q.id,q.revision,q.image,q.hints
                FROM member m JOIN question q ON q.id=m.question_id WHERE m.pack_id=? ORDER BY q.id", packId);
            using var rows = cmd.ExecuteReader();
            while (rows.Read())
            {
                var question = new QuestionData(rows.GetString(0), rows.GetString(1), (QuestionDifficulty)rows.GetInt(2),
                    rows.GetInt(3) != 0, rows.GetString(4), rows.GetInt(5), rows.GetString(6));
                question.Tipps.AddRange(JsonConvert.DeserializeObject<string[]>(rows.GetString(7)) ?? Array.Empty<string>());
                list.Add(question);
            }

            return list;
        }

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

            var ids = new HashSet<string>(StringComparer.Ordinal);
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
        ///     Rejects missing or oversized persisted identifiers.
        /// </summary>
        /// <param name="value">The identifier to validate.</param>
        private static void RequireId(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > 128)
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
        private static void InsertProgress(SqliteConnection db, string profileId, string packId, QuestionProgress item) =>
            Execute(db, @"INSERT INTO progress(profile_id,pack_id,question_id,position,revision,answer,result,solved,hints)
                VALUES(?,?,?,?,?,COALESCE(?,''),?,?,?)", profileId, packId, item.QuestionId, item.Position, item.Revision,
                item.Answer, (int)item.Result, item.Solved ? 1 : 0, item.Hints);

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
                    db.ExecuteNonQuery("PRAGMA busy_timeout=5000");
                    db.ExecuteNonQuery("PRAGMA foreign_keys=ON");
                    if (!initialized)
                    {
                        Migrate(db);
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
            db.ExecuteNonQuery("BEGIN IMMEDIATE");
            try
            {
                var value = operation();
                db.ExecuteNonQuery("COMMIT");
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
                    db.ExecuteNonQuery("ROLLBACK");
                }

                throw;
            }
        }

        /// <summary>
        ///     Creates the initial schema transactionally and rejects databases created by unsupported newer versions.
        /// </summary>
        /// <param name="db">The open database connection.</param>
        private static void Migrate(SqliteConnection db) => Transaction(db, () =>
        {
            var version = Scalar(db, "PRAGMA user_version");
            if (version > SchemaVersion)
            {
                throw new InvalidDataException("This database requires a newer version of Musicmania.");
            }

            if (version == 0)
            {
                foreach (var statement in SchemaV1.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (!string.IsNullOrWhiteSpace(statement))
                    {
                        db.ExecuteNonQuery(statement);
                    }
                }
                db.ExecuteNonQuery("PRAGMA user_version=1");
            }

            return true;
        });

        /// <summary>
        ///     Creates a parameterized SQLite command. The caller owns its disposal.
        /// </summary>
        /// <param name="db">The open database connection.</param>
        /// <param name="sql">The SQL statement with positional placeholders.</param>
        /// <param name="arguments">The bound integer and string values.</param>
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
    }
}
