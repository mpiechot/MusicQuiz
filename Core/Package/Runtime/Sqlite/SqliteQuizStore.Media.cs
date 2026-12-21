#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using CsSqlite;
using Musicmania.Questions;
using Newtonsoft.Json;

namespace Musicmania.Sqlite
{
    public sealed partial class SqliteQuizStore
    {
        private const long MaxMediaBytes = 32 * 1024 * 1024;
        private const long MaxPackageBytes = 256 * 1024 * 1024;
        private const string Manifest = "manifest.json";
        private const string LocalPrefix = "media://";

        private string MediaRoot => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "Media");

        /// <summary>Finds an app-managed file by its stable resource identifier.</summary>
        public Task<string?> ResolveMediaAsync(string id, CancellationToken token) =>
            Run<string?>(db =>
            {
                var media = ReadMedia(db, id);
                if (media == null)
                {
                    return null;
                }

                var file = Path.Combine(MediaRoot, media.FileName);
                return File.Exists(file) ? file : null;
            }, token);

        /// <summary>Registers a trusted HTTPS MP3 explicitly authorized for quiz playback.</summary>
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

        public Task<(Uri Locator, int Version, bool AllowCache)?> ResolveWebClipAsync(string id, CancellationToken token) =>
            Run<(Uri Locator, int Version, bool AllowCache)?>(db =>
            {
                using var command = Command(db, "SELECT locator,version,cache_allowed FROM web_clip WHERE id=?", id);
                using var reader = command.ExecuteReader();
                return reader.Read() ? (new Uri(reader.GetString(0)), reader.GetInt(1), reader.GetInt(2) != 0) : null;
            }, token);

        /// <summary>Imports an independent MP3 excerpt using an installed FFmpeg executable.</summary>
        public Task<string> ImportClipAsync(string audioPath, TimeSpan start, TimeSpan duration, string ffmpegExecutable,
            string attribution, string license, bool allowExport, CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(ffmpegExecutable))
            {
                throw new ArgumentException("An installed FFmpeg executable is required.", nameof(ffmpegExecutable));
            }

            if (start < TimeSpan.Zero || duration <= TimeSpan.Zero || duration > TimeSpan.FromMinutes(2))
            {
                throw new ArgumentOutOfRangeException(nameof(duration));
            }

            return Run(db =>
            {
                Directory.CreateDirectory(MediaRoot);
                var scratch = Path.Combine(MediaRoot, Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    var configuration = new ProcessStartInfo(ffmpegExecutable)
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardError = true,
                    };
                    foreach (var argument in new[]
                    {
                        "-nostdin", "-v", "error", "-ss", start.TotalSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        "-i", Path.GetFullPath(audioPath), "-t", duration.TotalSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        "-map", "0:a:0", "-vn", "-c:a", "libmp3lame", "-b:a", "128k", "-map_metadata", "-1", "-f", "mp3", scratch,
                    })
                    {
                        configuration.ArgumentList.Add(argument);
                    }

                    using var process = Process.Start(configuration) ?? throw new IOException("FFmpeg could not be started.");
                    var errors = process.StandardError.ReadToEndAsync();
                    using var cancellation = token.Register(() =>
                    {
                        try
                        {
                            if (!process.HasExited)
                            {
                                process.Kill();
                            }
                        }
                        catch (InvalidOperationException)
                        {
                        }
                    });
                    process.WaitForExit();
                    token.ThrowIfCancellationRequested();
                    if (process.ExitCode != 0 || !File.Exists(scratch))
                    {
                        throw new InvalidDataException("FFmpeg could not create the selected audio excerpt.");
                    }

                    _ = errors.GetAwaiter().GetResult();
                    var length = new FileInfo(scratch).Length;
                    if (length == 0 || length > MaxMediaBytes)
                    {
                        throw new InvalidDataException("The generated excerpt has an invalid size.");
                    }

                    var media = new PortableMedia
                    {
                        Id = Hash(scratch), Extension = ".mp3", Bytes = length,
                        Attribution = attribution, License = license,
                        ExportAllowed = allowExport && !string.IsNullOrWhiteSpace(license),
                    };
                    StoreMedia(db, media, scratch);
                    return LocalPrefix + media.Id;
                }
                finally
                {
                    File.Delete(scratch);
                }
            }, token);
        }

        /// <summary>Writes a versioned question package and only embeds explicitly released media.</summary>
        public async Task ExportPackageAsync(string packId, string target, bool includeMedia, CancellationToken token)
        {
            var pack = await ReadPackAsync(packId, token).ConfigureAwait(false);
            await Run(db =>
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
                var temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    using (var zip = ZipFile.Open(temporary, ZipArchiveMode.Create))
                    {
                        var manifest = new PortablePack { Format = 1, Pack = pack, Media = media.Values.ToArray() };
                        using (var writer = new StreamWriter(zip.CreateEntry(Manifest).Open()))
                        {
                            writer.Write(JsonConvert.SerializeObject(manifest));
                        }

                        foreach (var asset in media.Values)
                        {
                            token.ThrowIfCancellationRequested();
                            zip.CreateEntryFromFile(Path.Combine(MediaRoot, asset.FileName), "media/" + asset.FileName);
                        }
                    }

                    token.ThrowIfCancellationRequested();
                    File.Move(temporary, target);
                }
                finally
                {
                    File.Delete(temporary);
                }

                return true;
            }, token).ConfigureAwait(false);
        }

        /// <summary>Validates an entire package before installing its definition and released media.</summary>
        public Task ImportPackageAsync(string source, CancellationToken token) =>
            Run(db =>
            {
                using var zip = ZipFile.OpenRead(source);
                if (zip.Entries.Count > 1024 || zip.Entries.Sum(entry => entry.Length) > MaxPackageBytes
                    || zip.Entries.Select(entry => entry.FullName).Distinct(StringComparer.OrdinalIgnoreCase).Count() != zip.Entries.Count)
                {
                    throw new InvalidDataException("The package exceeds the entry limit or contains duplicate entries.");
                }

                var manifestEntry = zip.GetEntry(Manifest) ?? throw new InvalidDataException("Missing package manifest.");
                if (manifestEntry.Length > 4 * 1024 * 1024)
                {
                    throw new InvalidDataException("Package manifest is too large.");
                }

                var manifest = JsonConvert.DeserializeObject<PortablePack>(
                    System.Text.Encoding.UTF8.GetString(ReadEntry(manifestEntry, 4 * 1024 * 1024, token)));
                if (manifest == null || manifest.Format != 1 || manifest.Pack == null || manifest.Media == null)
                {
                    throw new InvalidDataException("Unsupported package format.");
                }

                ValidatePack(manifest.Pack);
                var expected = new HashSet<string>(StringComparer.Ordinal) { Manifest };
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
                var prepared = new List<(PortableMedia Asset, string Temp)>();
                try
                {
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

                    return Transaction(db, () =>
                    {
                        var count = Install(db, manifest.Pack, token, portable: true);
                        foreach (var item in prepared)
                        {
                            StoreMedia(db, item.Asset, item.Temp);
                        }

                        token.ThrowIfCancellationRequested();
                        return count;
                    });
                }
                finally
                {
                    foreach (var item in prepared)
                    {
                        File.Delete(item.Temp);
                    }
                }
            }, token);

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

        private static QuestionData CopyDefinition(QuestionData question, string audio, string image)
        {
            var copy = new QuestionData(question.Solution, audio, question.Difficulty,
                question.AskForExactName, question.Id, question.Revision, image);
            copy.Tipps.AddRange(question.Tipps);
            return copy;
        }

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

        private static bool IsAssetId(string id) =>
            id != null && id.Length == 64 && id.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f');

        private static string Hash(string file)
        {
            using var stream = File.OpenRead(file);
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty).ToLowerInvariant();
        }

        private void StoreMedia(SqliteConnection db, PortableMedia media, string staged)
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

        private sealed class PortablePack
        {
            public int Format { get; set; }

            public QuestionPack? Pack { get; set; }

            public PortableMedia[] Media { get; set; } = Array.Empty<PortableMedia>();
        }

        private sealed class PortableMedia
        {
            public string Id { get; set; } = string.Empty;

            public string Extension { get; set; } = string.Empty;

            public long Bytes { get; set; }

            public string Attribution { get; set; } = string.Empty;

            public string License { get; set; } = string.Empty;

            public bool ExportAllowed { get; set; }

            [JsonIgnore]
            public string FileName => Id + Extension;
        }
    }
}
