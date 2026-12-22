#nullable enable

namespace Musicmania.Sqlite
{
    /// <content>
    ///     Defines the versioned schema for quiz storage.
    /// </content>
    public sealed partial class SqliteQuizStore
    {
        private const string SchemaDefinition = @"
            CREATE TABLE pack(
                id TEXT PRIMARY KEY NOT NULL, name TEXT NOT NULL, description TEXT NOT NULL,
                author TEXT NOT NULL, version INTEGER NOT NULL CHECK(version>0), cover TEXT NOT NULL,
                source TEXT NOT NULL, public_allowed INTEGER NOT NULL CHECK(public_allowed IN (0,1)));
            CREATE TABLE question(
                id TEXT PRIMARY KEY NOT NULL, revision INTEGER NOT NULL CHECK(revision>0), solution TEXT NOT NULL,
                exact INTEGER NOT NULL CHECK(exact IN (0,1)), difficulty INTEGER NOT NULL CHECK(difficulty BETWEEN 0 AND 4),
                hints TEXT NOT NULL, audio TEXT NOT NULL, image TEXT NOT NULL);
            CREATE TABLE member(
                pack_id TEXT NOT NULL REFERENCES pack(id) ON DELETE CASCADE,
                question_id TEXT NOT NULL REFERENCES question(id),
                PRIMARY KEY(pack_id,question_id));
            CREATE INDEX member_question ON member(question_id);
            CREATE TABLE pack_progress(
                profile_id TEXT NOT NULL, pack_id TEXT NOT NULL REFERENCES pack(id) ON DELETE CASCADE,
                pack_version INTEGER NOT NULL, created_at TEXT NOT NULL, changed_at TEXT NOT NULL,
                PRIMARY KEY(profile_id,pack_id));
            CREATE TABLE progress(
                profile_id TEXT NOT NULL, pack_id TEXT NOT NULL, question_id TEXT NOT NULL REFERENCES question(id),
                position INTEGER NOT NULL CHECK(position>0), revision INTEGER NOT NULL CHECK(revision>0),
                answer TEXT NOT NULL, result INTEGER NOT NULL CHECK(result BETWEEN 0 AND 3),
                solved INTEGER NOT NULL CHECK(solved IN (0,1)), hints INTEGER NOT NULL CHECK(hints>=0),
                PRIMARY KEY(profile_id,pack_id,question_id), UNIQUE(profile_id,pack_id,position),
                FOREIGN KEY(profile_id,pack_id) REFERENCES pack_progress(profile_id,pack_id) ON DELETE CASCADE);
            CREATE TABLE web_clip(
                id TEXT PRIMARY KEY NOT NULL, version INTEGER NOT NULL CHECK(version>0), locator TEXT NOT NULL,
                attribution TEXT NOT NULL, license TEXT NOT NULL, cache_allowed INTEGER NOT NULL CHECK(cache_allowed IN (0,1)));
            CREATE TABLE media(
                id TEXT PRIMARY KEY NOT NULL, kind TEXT NOT NULL, source TEXT NOT NULL,
                locator TEXT NOT NULL UNIQUE, sha256 TEXT UNIQUE, bytes INTEGER, mime TEXT NOT NULL,
                attribution TEXT NOT NULL, license TEXT NOT NULL, export_allowed INTEGER NOT NULL CHECK(export_allowed IN (0,1)));
        ";

        // Additive table that also existing development databases of schema 2 receive on open, so removing a pack
        // does not require a fresh database.
        private const string RemovedPackDefinition = @"
            CREATE TABLE IF NOT EXISTS removed_pack(id TEXT PRIMARY KEY NOT NULL, removed_at TEXT NOT NULL)";
    }
}
