#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Musicmania.Questions;
using Newtonsoft.Json;

namespace Musicmania.Sqlite
{
    /// <summary>
    ///     Reads and writes portable question-pack archives.
    /// </summary>
    public sealed partial class SqliteQuizStore
    {
        private const int PortableFormatVersion = 1;
        private const int MaxManifestBytes = 4 * 1024 * 1024;
        private const int MaxPackageEntries = 1024;
        private const long MaxPackageBytes = 256 * 1024 * 1024;
        private const string ManifestEntryName = "manifest.json";

        /// <summary>
        ///     Writes a versioned question package and only embeds explicitly released media.
        /// </summary>
        /// <param name="packId">The installed pack to export.</param>
        /// <param name="target">The path for the new package archive.</param>
        /// <param name="includeMedia">Whether to include media that permits redistribution.</param>
        /// <param name="token">The token that cancels export before the archive is published.</param>
        /// <returns>A task that completes after the archive is written.</returns>
        public async Task ExportPackageAsync(Guid packId, string target, bool includeMedia, CancellationToken token)
        {
            var pack = await ReadPackAsync(packId, token).ConfigureAwait(false);
            var manifest = await Run(db =>
            {
                var media = new Dictionary<string, PortableMedia>(StringComparer.Ordinal);
                string GetExportKey(string key)
                {
                    if (!includeMedia || !key.StartsWith(LocalPrefix, StringComparison.Ordinal))
                    {
                        return string.Empty;
                    }

                    var asset = ReadMedia(db, key.Substring(LocalPrefix.Length));
                    if (asset == null || !asset.ExportAllowed || string.IsNullOrWhiteSpace(asset.License)
                        || !File.Exists(Path.Combine(MediaRoot, asset.FileName)))
                    {
                        return string.Empty;
                    }

                    media[asset.Id] = asset;
                    return key;
                }

                pack.Cover = GetExportKey(pack.Cover);
                pack.Questions = pack.Questions.Select(question => CopyDefinition(question, GetExportKey(question.AudioResourceKey), GetExportKey(question.ImageResourceKey))).ToArray();
                return new PortablePack { Format = PortableFormatVersion, Pack = pack, Media = media.Values.ToArray() };
            }, token).ConfigureAwait(false);

            await Task.Run(() =>
            {
                var temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    using (var zip = ZipFile.Open(temporary, ZipArchiveMode.Create))
                    {
                        using (var writer = new StreamWriter(zip.CreateEntry(ManifestEntryName).Open()))
                        {
                            writer.Write(JsonConvert.SerializeObject(manifest));
                        }

                        foreach (var asset in manifest.Media)
                        {
                            token.ThrowIfCancellationRequested();
                            zip.CreateEntryFromFile(Path.Combine(MediaRoot, asset.FileName), "media/" + asset.FileName);
                        }
                    }

                    using (var zip = ZipFile.OpenRead(temporary))
                    {
                        ReadManifestEntry(zip);
                    }

                    token.ThrowIfCancellationRequested();
                    File.Move(temporary, target);
                }
                finally
                {
                    File.Delete(temporary);
                }
            }, token).ConfigureAwait(false);
        }

        /// <summary>
        ///     Validates a package before installing its questions and released media.
        /// </summary>
        /// <param name="source">The path to the package archive.</param>
        /// <param name="token">The token that cancels import before commit.</param>
        /// <returns>A task that completes after the pack is installed.</returns>
        public async Task ImportPackageAsync(string source, CancellationToken token)
        {
            var prepared = new List<(PortableMedia Asset, string Temp)>();
            try
            {
                var pack = await Task.Run(() => PreparePackage(source, prepared, token), token).ConfigureAwait(false);
                await Run(db =>
                {
                    var published = new List<string>();
                    return Transaction(db, () =>
                    {
                        var count = Install(db, pack, token, portable: true);
                        foreach (var item in prepared)
                        {
                            token.ThrowIfCancellationRequested();
                            StoreMedia(db, item.Asset, item.Temp, published);
                        }

                        token.ThrowIfCancellationRequested();
                        return count;
                    }, () => DeleteFiles(published));
                }, token).ConfigureAwait(false);
            }
            finally
            {
                DeleteFiles(prepared.Select(item => item.Temp));
            }
        }

        /// <summary>
        ///     Deletes temporary files or compensates files published by a failed transaction.
        /// </summary>
        /// <param name="paths">The files to remove.</param>
        private static void DeleteFiles(IEnumerable<string> paths)
        {
            foreach (var path in paths)
            {
                File.Delete(path);
            }
        }

        /// <summary>
        ///     Applies the same archive limits on exports and imports before either can be published.
        /// </summary>
        /// <param name="zip">The archive to validate.</param>
        /// <returns>The manifest entry of an archive within the format limits.</returns>
        private static ZipArchiveEntry ReadManifestEntry(ZipArchive zip)
        {
            if (zip.Entries.Count > MaxPackageEntries || zip.Entries.Sum(entry => entry.Length) > MaxPackageBytes
                || zip.Entries.Select(entry => entry.FullName).Distinct(StringComparer.OrdinalIgnoreCase).Count() != zip.Entries.Count)
            {
                throw new InvalidDataException("The package exceeds the entry limit or contains duplicate entries.");
            }

            var manifestEntry = zip.GetEntry(ManifestEntryName) ?? throw new InvalidDataException("Missing package manifest.");
            if (manifestEntry.Length > MaxManifestBytes)
            {
                throw new InvalidDataException("Package manifest is too large.");
            }

            return manifestEntry;
        }

        /// <summary>
        ///     Validates archive membership, bounds, media references and file hashes before the database transaction; stages only allowlisted media.
        /// </summary>
        /// <param name="source">The portable archive path.</param>
        /// <param name="prepared">The staged media files that the caller owns and must clean up.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>The validated pack with rewritten or verified media references.</returns>
        private QuestionPack PreparePackage(string source, ICollection<(PortableMedia Asset, string Temp)> prepared, CancellationToken token)
        {
            using var zip = ZipFile.OpenRead(source);
            var manifestEntry = ReadManifestEntry(zip);
            var manifest = JsonConvert.DeserializeObject<PortablePack>(
                Encoding.UTF8.GetString(ReadEntry(manifestEntry, MaxManifestBytes, token)));
            if (manifest == null || manifest.Format != PortableFormatVersion || manifest.Pack == null || manifest.Media == null)
            {
                throw new InvalidDataException("Unsupported package format.");
            }

            ValidatePack(manifest.Pack);
            var expected = new HashSet<string>(StringComparer.Ordinal) { ManifestEntryName };
            var assets = new Dictionary<string, PortableMedia>(StringComparer.Ordinal);
            foreach (var media in manifest.Media)
            {
                if (media == null || !IsAssetId(media.Id) || media.Extension is not (".mp3" or ".jpg" or ".png")
                    || media.Bytes <= 0 || media.Bytes > MaxMediaBytes || !media.ExportAllowed
                    || string.IsNullOrWhiteSpace(media.License) || !assets.TryAdd(media.Id, media))
                {
                    throw new InvalidDataException("Invalid or unauthorized media entry.");
                }

                expected.Add("media/" + media.FileName);
            }

            if (!expected.SetEquals(zip.Entries.Select(entry => entry.FullName)) ||
                zip.Entries.Any(entry => ((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000))
            {
                throw new InvalidDataException("Unexpected file or symbolic link in the package.");
            }

            string GetImportKey(string key, bool audio)
            {
                if (string.IsNullOrEmpty(key))
                {
                    return string.Empty;
                }

                if (!key.StartsWith(LocalPrefix, StringComparison.Ordinal) ||
                    !assets.TryGetValue(key.Substring(LocalPrefix.Length), out var asset) ||
                    (asset.Extension == ".mp3") != audio)
                {
                    throw new InvalidDataException("A media reference has no matching embedded asset.");
                }

                return key;
            }

            manifest.Pack.Cover = GetImportKey(manifest.Pack.Cover, false);
            manifest.Pack.Questions = manifest.Pack.Questions.Select(question =>
                CopyDefinition(question, GetImportKey(question.AudioResourceKey, true),
                    GetImportKey(question.ImageResourceKey, false))).ToArray();

            Directory.CreateDirectory(MediaRoot);
            foreach (var asset in assets.Values)
            {
                var entry = zip.GetEntry("media/" + asset.FileName)!;
                if (entry.Length != asset.Bytes)
                {
                    throw new InvalidDataException("Unexpected media length.");
                }

                var temporary = Path.Combine(MediaRoot, Guid.NewGuid().ToString("N") + ".tmp");
                prepared.Add((asset, temporary));
                var contents = ReadEntry(entry, MaxMediaBytes, token);
                if (!HasMediaHeader(contents, asset.Extension))
                {
                    throw new InvalidDataException("A media file does not match its declared format.");
                }

                File.WriteAllBytes(temporary, contents);
                if (Hash(temporary) != asset.Id)
                {
                    throw new InvalidDataException("Media hash mismatch.");
                }
            }

            return manifest.Pack;
        }

        /// <summary>
        ///     Reads an archive entry with an explicit expanded-size limit, independent of the reported ZIP metadata.
        /// </summary>
        /// <param name="entry">The archive entry to read.</param>
        /// <param name="maxBytes">The maximum permitted uncompressed byte count.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>The validated entry bytes.</returns>
        private static byte[] ReadEntry(ZipArchiveEntry entry, long maxBytes, CancellationToken token)
        {
            using var source = entry.Open();
            using var output = new MemoryStream();
            var buffer = new byte[81920];
            int read;
            while ((read = source.Read(buffer, 0, buffer.Length)) != 0)
            {
                token.ThrowIfCancellationRequested();
                if (output.Length + read > maxBytes || output.Length + read > entry.Length)
                {
                    throw new InvalidDataException("A decompressed entry exceeds its expected size.");
                }

                output.Write(buffer, 0, read);
            }

            return output.ToArray();
        }

        /// <summary>
        ///     Copies a question definition with replacement media keys, without copying progress or changing identity.
        /// </summary>
        /// <param name="question">The source definition.</param>
        /// <param name="audio">The replacement audio key.</param>
        /// <param name="image">The replacement image key.</param>
        /// <returns>The copied definition with its existing hints and revision.</returns>
        private static QuestionData CopyDefinition(QuestionData question, string audio, string image)
        {
            var copy = new QuestionData(question.Solution, audio, question.Difficulty,
                question.AskForExactName, question.Id, question.Revision, image);
            copy.Tipps.AddRange(question.Tipps);
            return copy;
        }

        /// <summary>
        ///     Checks the basic file signature against the allowed declared extension; this is not complete media decoding or license verification.
        /// </summary>
        /// <param name="bytes">The media contents.</param>
        /// <param name="extension">The declared extension.</param>
        /// <returns>Whether the signature matches a supported format.</returns>
        private static bool HasMediaHeader(byte[] bytes, string extension)
        {
            if (bytes.Length < 8)
            {
                return false;
            }

            return extension switch
            {
                ".mp3" => (bytes[0] == 'I' && bytes[1] == 'D' && bytes[2] == '3')
                    || (bytes[0] == 0xff && (bytes[1] & 0xe0) == 0xe0),
                ".jpg" => bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff,
                ".png" => bytes.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
                _ => false,
            };
        }

        /// <summary>
        ///     Represents the versioned exchange manifest without personal progress.
        /// </summary>
        private sealed class PortablePack
        {
            /// <summary>
            ///     Gets or sets the portable manifest format version.
            /// </summary>
            public int Format { get; set; }

            /// <summary>
            ///     Gets or sets the portable pack definition.
            /// </summary>
            public QuestionPack? Pack { get; set; }

            /// <summary>
            ///     Gets or sets the explicitly released media entries contained in the archive.
            /// </summary>
            public PortableMedia[] Media { get; set; } = Array.Empty<PortableMedia>();
        }
    }
}
