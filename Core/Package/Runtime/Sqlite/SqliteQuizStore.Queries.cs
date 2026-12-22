#nullable enable

namespace Musicmania.Sqlite
{
    /// <content>
    ///     Declares SQL statements used by the catalog, progress store and media registry.
    /// </content>
    public sealed partial class SqliteQuizStore
    {
        private const string SelectPackSummaries = @"
            SELECT p.id,p.name,p.cover,p.version,COUNT(m.question_id),
            COALESCE(SUM(q.solved),0),p.description
            FROM pack p LEFT JOIN member m ON m.pack_id=p.id
            LEFT JOIN progress q ON q.pack_id=p.id AND q.question_id=m.question_id AND q.profile_id=?
            GROUP BY p.id ORDER BY p.name,p.id";

        private const string UpsertPackProgress = @"
            INSERT INTO pack_progress(profile_id,pack_id,pack_version,created_at,changed_at)
            VALUES(?,?,?,?,?) ON CONFLICT(profile_id,pack_id) DO UPDATE SET pack_version=excluded.pack_version";

        private const string SelectQuestionProgress = @"
            SELECT question_id,position,revision,answer,result,solved,hints
            FROM progress WHERE profile_id=? AND pack_id=?";

        private const string UpdateQuestionProgress = @"
            UPDATE progress SET revision=?,answer=COALESCE(?,''),result=?,solved=MAX(solved,?),hints=?
            WHERE profile_id=? AND pack_id=? AND question_id=?";

        private const string SelectChangedRowCount = "SELECT changes()";

        private const string TouchPackProgress = "UPDATE pack_progress SET changed_at=? WHERE profile_id=? AND pack_id=?";

        private const string DeletePackProgress = "DELETE FROM pack_progress WHERE profile_id=? AND pack_id=?";

        private const string SelectPackMetadata = "SELECT id,name,description,author,version,cover FROM pack WHERE id=?";

        private const string SelectPackMembers = "SELECT question_id FROM member WHERE pack_id=?";

        private const string UpsertPack = @"
            INSERT INTO pack(id,name,description,author,version,cover,source,public_allowed)
            VALUES(?,?,COALESCE(?,''),COALESCE(?,''),?,COALESCE(?,''),'local',0)
            ON CONFLICT(id) DO UPDATE SET name=excluded.name,description=excluded.description,author=excluded.author,
            version=excluded.version,
            cover=CASE WHEN ?=1 AND excluded.cover='' THEN pack.cover ELSE excluded.cover END";

        private const string ClearPackMembers = "DELETE FROM member WHERE pack_id=?";

        private const string DeletePack = "DELETE FROM pack WHERE id=?";

        private const string InsertRemovedPack = "INSERT OR REPLACE INTO removed_pack(id,removed_at) VALUES(?,?)";

        private const string SelectRemovedPacks = "SELECT id FROM removed_pack";

        private const string ClearRemovedPacks = "DELETE FROM removed_pack";

        private const string SelectQuestionRevision = "SELECT revision FROM question WHERE id=?";

        private const string CountConflictingQuestionDefinitions = @"
            SELECT COUNT(*) FROM question WHERE id=? AND
            (solution<>? OR exact<>? OR difficulty<>? OR hints<>?
            OR (audio<>COALESCE(?,'') AND (?=0 OR (audio<>'' AND COALESCE(?,'')<>'')))
            OR (image<>COALESCE(?,'') AND (?=0 OR (image<>'' AND COALESCE(?,'')<>''))))";

        private const string UpsertQuestion = @"
            INSERT INTO question(id,revision,solution,exact,difficulty,hints,audio,image)
            VALUES(?,?,?,?,?,?,COALESCE(?,''),COALESCE(?,'')) ON CONFLICT(id) DO UPDATE SET revision=excluded.revision,
            solution=excluded.solution,exact=excluded.exact,difficulty=excluded.difficulty,
            hints=excluded.hints,
            audio=CASE WHEN ?=1 AND excluded.audio='' THEN question.audio ELSE excluded.audio END,
            image=CASE WHEN ?=1 AND excluded.image='' THEN question.image ELSE excluded.image END
            WHERE excluded.revision>question.revision";

        private const string FillQuestionMediaReferences = @"
            UPDATE question SET audio=CASE WHEN audio='' THEN COALESCE(?,'') ELSE audio END,
            image=CASE WHEN image='' THEN COALESCE(?,'') ELSE image END WHERE id=?";

        private const string InsertPackMember = "INSERT INTO member(pack_id,question_id) VALUES(?,?)";

        private const string SelectPackQuestions = @"
            SELECT q.solution,q.audio,q.difficulty,q.exact,q.id,q.revision,q.image,q.hints
            FROM member m JOIN question q ON q.id=m.question_id WHERE m.pack_id=? ORDER BY q.id";

        private const string SelectPackVersion = "SELECT version FROM pack WHERE id=?";

        private const string InsertQuestionProgress = @"
            INSERT INTO progress(profile_id,pack_id,question_id,position,revision,answer,result,solved,hints)
            VALUES(?,?,?,?,?,COALESCE(?,''),?,?,?)";

        private const string ConfigureBusyTimeout = "PRAGMA busy_timeout=5000";

        private const string EnableForeignKeys = "PRAGMA foreign_keys=ON";

        private const string BeginTransaction = "BEGIN IMMEDIATE";

        private const string CommitTransaction = "COMMIT";

        private const string RollbackTransaction = "ROLLBACK";

        private const string ReadSchemaVersion = "PRAGMA user_version";

        private const string UpsertWebClip = @"
            INSERT INTO web_clip(id,version,locator,attribution,license,cache_allowed)
            VALUES(?,?,?,COALESCE(?,''),?,?) ON CONFLICT(id) DO UPDATE SET version=excluded.version,
            locator=excluded.locator,attribution=excluded.attribution,license=excluded.license,
            cache_allowed=excluded.cache_allowed WHERE excluded.version>=web_clip.version";

        private const string SelectWebClip = "SELECT locator,version,cache_allowed FROM web_clip WHERE id=?";

        private const string InsertLocalMedia = @"
            INSERT INTO media(id,kind,source,locator,sha256,bytes,mime,attribution,license,export_allowed)
            VALUES(?,?,'local',?,?,?,?,COALESCE(?,''),COALESCE(?,''),?)
            ON CONFLICT(id) DO NOTHING";

        private const string SelectLocalMedia = "SELECT locator,bytes,attribution,license,export_allowed FROM media WHERE id=?";

        private static readonly string WriteSchemaVersion = $"PRAGMA user_version={SchemaVersion}";
    }
}
