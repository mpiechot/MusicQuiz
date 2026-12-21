#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using CsSqlite;
using Newtonsoft.Json;

namespace Musicmania.Sqlite
{
    /// <summary>
    ///     Finds and stores quiz media and authorized web clip metadata.
    /// </summary>
    public sealed partial class SqliteQuizStore
    {
        private const long MaxMediaBytes = 32 * 1024 * 1024;
        private const string LocalPrefix = "media://";

        /// <summary>
        ///     Gets the permanent, content-addressed media directory next to the database.
        /// </summary>
        private string MediaRoot => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "Media");

        /// <inheritdoc />
        public Task<string?> ResolveMediaAsync(string id, CancellationToken cancellationToken) =>
            Run<string?>(db =>
            {
                var media = ReadMedia(db, id);
                if (media == null)
                {
                    return null;
                }

                var file = Path.Combine(MediaRoot, media.FileName);
                return File.Exists(file) ? file : null;
            }, cancellationToken);

        /// <summary>
        ///     Registers a trusted HTTPS MP3 explicitly authorized for quiz playback.
        /// </summary>
        /// <param name="id">The stable clip identifier.</param>
        /// <param name="version">The clip version used for cache identity and to reject stale entries.</param>
        /// <param name="locator">The HTTPS location without embedded credentials.</param>
        /// <param name="attribution">The credit for the clip.</param>
        /// <param name="license">The license allowing quiz playback.</param>
        /// <param name="allowCache">Whether the license permits storing a cached copy.</param>
        /// <param name="token">The token that cancels registration.</param>
        /// <returns>A task that completes after registration.</returns>
        public Task RegisterWebClipAsync(string id, int version, Uri locator, string attribution, string license,
            bool allowCache, CancellationToken token)
        {
            RequireId(id);
            if (version < 1 || string.IsNullOrWhiteSpace(license) || !locator.IsAbsoluteUri ||
                locator.Scheme != Uri.UriSchemeHttps || locator.UserInfo.Length != 0 ||
                locator.Query.Length != 0 || locator.Fragment.Length != 0)
            {
                throw new InvalidDataException("A versioned web clip needs a license and a credential-free HTTPS locator.");
            }

            return Run(db =>
            {
                Execute(db, @"INSERT INTO web_clip(id,version,locator,attribution,license,cache_allowed)
                    VALUES(?,?,?,COALESCE(?,''),?,?) ON CONFLICT(id) DO UPDATE SET version=excluded.version,
                    locator=excluded.locator,attribution=excluded.attribution,license=excluded.license,
                    cache_allowed=excluded.cache_allowed WHERE excluded.version>=web_clip.version",
                    id, version, locator.AbsoluteUri, attribution, license, allowCache ? 1 : 0);
                return true;
            }, token);
        }

        /// <inheritdoc />
        public Task<(Uri Locator, int Version, bool AllowCache)?> ResolveWebClipAsync(string id, CancellationToken cancellationToken) =>
            Run<(Uri Locator, int Version, bool AllowCache)?>(db =>
            {
                using var command = Command(db, "SELECT locator,version,cache_allowed FROM web_clip WHERE id=?", id);
                using var reader = command.ExecuteReader();
                return reader.Read() ? (new Uri(reader.GetString(0)), reader.GetInt(1), reader.GetInt(2) != 0) : null;
            }, cancellationToken);

        /// <summary>
        ///     Imports an independent MP3 excerpt using an installed FFmpeg executable.
        /// </summary>
        /// <param name="audioPath">The source audio file.</param>
        /// <param name="start">The start of the excerpt within the source audio.</param>
        /// <param name="duration">The maximum length of the excerpt.</param>
        /// <param name="ffmpegExecutable">The path to the desktop FFmpeg executable.</param>
        /// <param name="attribution">The credit for the source audio.</param>
        /// <param name="license">The license under which it can be used.</param>
        /// <param name="allowExport">Whether the license permits this clip to be embedded in exports.</param>
        /// <param name="token">The token that cancels encoding or installation.</param>
        /// <returns>The resource key for the imported clip.</returns>
        public async Task<string> ImportClipAsync(string audioPath, TimeSpan start, TimeSpan duration, string ffmpegExecutable,
            string attribution, string license, bool allowExport, CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(ffmpegExecutable))
            {
                throw new ArgumentException("An installed FFmpeg executable is required.", nameof(ffmpegExecutable));
            }

            if (start < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(start));
            }

            if (duration <= TimeSpan.Zero || duration > TimeSpan.FromMinutes(2))
            {
                throw new ArgumentOutOfRangeException(nameof(duration));
            }

            var scratch = Path.Combine(MediaRoot, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                var media = await Task.Run(() =>
                {
                    Directory.CreateDirectory(MediaRoot);
                    FfmpegClipEncoder.Encode(ffmpegExecutable, audioPath, start, duration, scratch, token);
                    var length = new FileInfo(scratch).Length;
                    if (length == 0 || length > MaxMediaBytes)
                    {
                        throw new InvalidDataException("The generated excerpt has an invalid size.");
                    }

                    return new PortableMedia
                    {
                        Id = Hash(scratch),
                        Extension = ".mp3",
                        Bytes = length,
                        Attribution = attribution,
                        License = license,
                        ExportAllowed = allowExport && !string.IsNullOrWhiteSpace(license),
                    };
                }, token).ConfigureAwait(false);

                return await Run(db =>
                {
                    var published = new List<string>();
                    return Transaction(db, () =>
                    {
                        StoreMedia(db, media, scratch, published);
                        token.ThrowIfCancellationRequested();
                        return LocalPrefix + media.Id;
                    }, () => DeleteFiles(published));
                }, token).ConfigureAwait(false);
            }
            finally
            {
                File.Delete(scratch);
            }
        }

        /// <summary>
        ///     Validates a lowercase SHA-256 identifier before using it as a file reference.
        /// </summary>
        /// <param name="id">The candidate media identifier.</param>
        /// <returns>Whether the identifier is a lowercase hexadecimal SHA-256 digest.</returns>
        private static bool IsAssetId(string id) =>
            id != null && id.Length == 64 && id.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f');

        /// <summary>
        ///     Computes the content identifier without loading the complete file into memory.
        /// </summary>
        /// <param name="file">The local media file to hash.</param>
        /// <returns>The lowercase hexadecimal SHA-256 digest.</returns>
        private static string Hash(string file)
        {
            using var stream = File.OpenRead(file);
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty).ToLowerInvariant();
        }

        /// <summary>
        ///     Publishes a staged file only if absent, verifies an existing file before reuse, and records newly published paths for rollback.
        /// </summary>
        /// <param name="db">The connection with an active transaction.</param>
        /// <param name="media">The validated media manifest entry.</param>
        /// <param name="staged">The staged file whose hash matches the entry.</param>
        /// <param name="published">The files created by the current transaction.</param>
        private void StoreMedia(SqliteConnection db, PortableMedia media, string staged, ICollection<string> published)
        {
            var existing = ReadMedia(db, media.Id);
            if (existing != null && existing.Extension != media.Extension)
            {
                throw new InvalidDataException("The same media hash already has a different type.");
            }

            var target = Path.Combine(MediaRoot, media.FileName);
            if (!File.Exists(target))
            {
                File.Move(staged, target);
                published.Add(target);
            }
            else if (Hash(target) != media.Id)
            {
                throw new InvalidDataException("Existing media does not match its stored hash.");
            }

            var mime = media.Extension == ".mp3" ? "audio/mpeg" : media.Extension == ".png" ? "image/png" : "image/jpeg";
            Execute(db, @"INSERT INTO media(id,kind,source,locator,sha256,bytes,mime,attribution,license,export_allowed)
                VALUES(?,?,'local',?,?,?,?,COALESCE(?,''),COALESCE(?,''),?)
                ON CONFLICT(id) DO NOTHING", media.Id, media.Extension == ".mp3" ? "audio" : "image",
                media.FileName, media.Id, checked((int)media.Bytes), mime, media.Attribution, media.License,
                media.ExportAllowed ? 1 : 0);
        }

        /// <summary>
        ///     Reads the local media metadata without opening the media file itself.
        /// </summary>
        /// <param name="db">The open database connection.</param>
        /// <param name="id">The content identifier.</param>
        /// <returns>The registered media metadata, or null if not installed.</returns>
        private static PortableMedia? ReadMedia(SqliteConnection db, string id)
        {
            if (!IsAssetId(id))
            {
                return null;
            }

            using var command = Command(db, "SELECT locator,bytes,attribution,license,export_allowed FROM media WHERE id=?", id);
            using var reader = command.ExecuteReader();
            return reader.Read() ? new PortableMedia
            {
                Id = id, Extension = Path.GetExtension(reader.GetString(0)), Bytes = reader.GetInt64(1),
                Attribution = reader.GetString(2), License = reader.GetString(3), ExportAllowed = reader.GetInt(4) != 0,
            } : null;
        }

        /// <summary>
        ///     Represents validated content metadata in a portable pack manifest.
        /// </summary>
        private sealed class PortableMedia
        {
            /// <summary>
            ///     Gets or sets the lowercase SHA-256 identifier.
            /// </summary>
            public string Id { get; set; } = string.Empty;

            /// <summary>
            ///     Gets or sets the permitted file extension.
            /// </summary>
            public string Extension { get; set; } = string.Empty;

            /// <summary>
            ///     Gets or sets the exact uncompressed file size in bytes.
            /// </summary>
            public long Bytes { get; set; }

            /// <summary>
            ///     Gets or sets the attribution credit for the media.
            /// </summary>
            public string Attribution { get; set; } = string.Empty;

            /// <summary>
            ///     Gets or sets the license recorded for the media.
            /// </summary>
            public string License { get; set; } = string.Empty;

            /// <summary>
            ///     Gets or sets a value indicating whether the media may be embedded in exports.
            /// </summary>
            public bool ExportAllowed { get; set; }

            /// <summary>
            ///     Gets the derived file name for the content-addressed media.
            /// </summary>
            [JsonIgnore]
            public string FileName => Id + Extension;
        }
    }
}
