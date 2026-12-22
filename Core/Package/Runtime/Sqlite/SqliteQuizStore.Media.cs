#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using CsSqlite;
using Musicmania.ResourceManagement;
using Newtonsoft.Json;

namespace Musicmania.Sqlite
{
    /// <content>
    ///     Finds and stores quiz media and authorized web clip metadata.
    /// </content>
    public sealed partial class SqliteQuizStore
    {
        private const long MaxMediaBytes = 32 * 1024 * 1024;
        private const string LocalPrefix = "media://";

        /// <summary>
        ///     Gets the permanent, content-addressed media directory next to the database.
        /// </summary>
        private string MediaRoot => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "Media");

        /// <inheritdoc />
        public Task<string?> ResolveLocalPathAsync(MediaContentHash hash, CancellationToken cancellationToken) =>
            Run<string?>(db =>
            {
                var media = ReadMedia(db, hash.ToString());
                return media == null ? null : Path.Combine(MediaRoot, media.FileName);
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
        public Task RegisterWebClipAsync(Guid id, int version, Uri locator, string attribution, string license,
            bool allowCache, CancellationToken token)
        {
            RequireId(id);
            if (version < 1 || string.IsNullOrWhiteSpace(license) || !locator.IsAbsoluteUri ||
                locator.Scheme != Uri.UriSchemeHttps || locator.UserInfo.Length != 0 ||
                locator.Query.Length != 0 || locator.Fragment.Length != 0)
            {
                throw new InvalidDataException("A versioned web clip needs a license and a credential-free HTTPS locator.");
            }

            return Run(db => Transaction(db, () =>
            {
                var current = ReadWebClip(db, id);
                if (current is { } registered && registered.Version == version &&
                    !string.Equals(registered.Locator.AbsoluteUri, locator.AbsoluteUri, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Changing the web clip location requires a new version.");
                }

                Execute(db, UpsertWebClip,
                    id, version, locator.AbsoluteUri, attribution, license, allowCache ? 1 : 0);
                return true;
            }), token);
        }

        /// <inheritdoc />
        public Task<(Uri Locator, int Version, bool AllowCache)?> ResolveWebClipAsync(Guid id, CancellationToken cancellationToken) =>
            Run(db => ReadWebClip(db, id), cancellationToken);

        private static (Uri Locator, int Version, bool AllowCache)? ReadWebClip(SqliteConnection db, Guid id)
        {
            using var command = Command(db, SelectWebClip, id);
            using var reader = command.ExecuteReader();
            return reader.Read() ? (new Uri(reader.GetString(0)), reader.GetInt(1), reader.GetInt(2) != 0) : null;
        }

        /// <summary>
        ///     Validates a lowercase SHA-256 identifier before using it as a file reference.
        /// </summary>
        /// <param name="id">The candidate media identifier.</param>
        /// <returns>Whether the identifier is a lowercase hexadecimal SHA-256 digest.</returns>
        private static bool IsAssetId(string id) =>
            MediaContentHash.TryParse(id, out _);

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

            using var command = Command(db, SelectLocalMedia, id);
            using var reader = command.ExecuteReader();
            if (!reader.Read())
            {
                return null;
            }

            return new PortableMedia
            {
                Id = id,
                Extension = Path.GetExtension(reader.GetString(0)),
                Bytes = reader.GetInt64(1),
                Attribution = reader.GetString(2),
                License = reader.GetString(3),
                ExportAllowed = reader.GetInt(4) != 0,
            };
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
            Execute(db, InsertLocalMedia, media.Id, media.Extension == ".mp3" ? "audio" : "image",
                media.FileName, media.Id, checked((int)media.Bytes), mime, media.Attribution, media.License,
                media.ExportAllowed ? 1 : 0);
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
