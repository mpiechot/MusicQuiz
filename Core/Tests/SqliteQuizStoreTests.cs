using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Sqlite;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Musicmania.Core.Tests
{
    /// <summary>
    ///     Exercises the real SQLite adapter using isolated temporary files and synthetic media.
    /// </summary>
    [TestFixture]
    public sealed class SqliteQuizStoreTests
    {
        private static readonly Guid GamesPackId = Guid.NewGuid();
        private static readonly Guid FavoritesPackId = Guid.NewGuid();
        private static readonly Guid AllPackId = Guid.NewGuid();
        private static readonly Guid SubsetPackId = Guid.NewGuid();
        private static readonly Guid AlphaId = Guid.NewGuid();
        private static readonly Guid BetaId = Guid.NewGuid();
        private static readonly Guid GammaId = Guid.NewGuid();

        private string directory = null!;
        private string database = null!;

        /// <summary>
        ///     Creates an isolated store directory for the next test.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "musicmania-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            database = Path.Combine(directory, "musicmania.db");
        }

        /// <summary>
        ///     Removes the test directory and its generated files.
        /// </summary>
        [TearDown]
        public void TearDown() => Directory.Delete(directory, recursive: true);

        /// <summary>
        ///     Verifies exact order, latest answer, sticky solved state and hints across store instances, independently for each profile and pack.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task ReopenRestoresOrderAndSolvedStateAndSeparatesProfilesAndPacks()
        {
            var a = Question(AlphaId, "Alpha");
            a.Tipps.Add("First hint");
            var b = Question(BetaId, "Beta");
            var store = new SqliteQuizStore(database);
            await store.InstallAsync(Pack(GamesPackId, a, b));
            await store.InstallAsync(Pack(FavoritesPackId, a));

            var original = await Open(store, GamesPackId);
            var answered = original.Questions.Single(item => item.Definition.Id == AlphaId);
            answered.SubmitAnswer("Alpha");
            answered.SubmitAnswer("Another answer");
            answered.RevealHint();
            await store.SaveAsync(GamesPackId, answered.CaptureProgress());

            var reopened = new SqliteQuizStore(database);
            var restored = await Open(reopened, GamesPackId);
            var question = restored.Questions.Single(item => item.Definition.Id == AlphaId);
            Assert.That(restored.Questions.Select(item => item.Definition.Id),
                Is.EqualTo(original.Questions.Select(item => item.Definition.Id)));
            Assert.That(question.Answer, Is.EqualTo("Another answer"));
            Assert.That(question.Result, Is.EqualTo(AnswerResult.Incorrect));
            Assert.That(question.IsSolved, Is.True);
            Assert.That(question.RevealedHints, Is.EqualTo(new[] { "First hint" }));
            Assert.That((await Open(new SqliteQuizStore(database, Guid.NewGuid()), GamesPackId)).Questions.All(item => !item.IsSolved), Is.True);
            Assert.That((await Open(reopened, FavoritesPackId)).Questions[0].IsSolved, Is.False);
        }

        /// <summary>
        ///     Verifies version updates append only new positions and reset removes the stored session.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task UpdatesPreserveNumbersAndAppendNewQuestionsThenResetRemovesProgress()
        {
            var a = Question(AlphaId, "Alpha");
            var b = Question(BetaId, "Beta");
            var c = Question(GammaId, "Gamma");
            var store = new SqliteQuizStore(database);
            await store.InstallAsync(Pack(GamesPackId, a, b));
            var first = await Open(store, GamesPackId);
            var oldNumber = first.Questions.Single(item => item.Definition.Id == BetaId).Number;
            var update = Pack(GamesPackId, b, c);
            update.Version = 2;
            await store.InstallAsync(update);

            var afterUpdate = await Open(store, GamesPackId);
            Assert.That(afterUpdate.Questions.Select(item => item.Number), Is.EqualTo(new[] { oldNumber, 3 }));
            await store.ResetAsync(GamesPackId, CancellationToken.None);
            var reset = await Open(store, GamesPackId);
            Assert.That(reset.Questions.Select(item => item.Number), Is.EqualTo(new[] { 1, 2 }));
        }

        /// <summary>
        ///     Verifies a newer pack version replaces revised hints and keeps the revealed hint count.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task NewerPackVersionUpdatesHintsAndKeepsRevealedCount()
        {
            var original = Question(AlphaId, "Alpha");
            original.Tipps.AddRange(new[] { "Old weak", "Old strong" });
            var store = new SqliteQuizStore(database);
            Assert.That(await store.GetInstalledPackVersionAsync(GamesPackId, CancellationToken.None), Is.EqualTo(0));
            await store.InstallAsync(Pack(GamesPackId, original));
            var session = await Open(store, GamesPackId);
            session.Questions[0].RevealHint();
            await store.SaveAsync(GamesPackId, session.Questions[0].CaptureProgress());

            var revised = new QuestionData("Alpha", string.Empty, QuestionDifficulty.Easy, true, AlphaId, 2);
            revised.Tipps.AddRange(new[] { "Weak", "Medium", "Strong" });
            var update = Pack(GamesPackId, revised);
            update.Version = 2;
            await store.InstallAsync(update);

            Assert.That(await store.GetInstalledPackVersionAsync(GamesPackId, CancellationToken.None), Is.EqualTo(2));
            var question = (await Open(new SqliteQuizStore(database), GamesPackId)).Questions[0];
            Assert.That(question.RevealedHints, Is.EqualTo(new[] { "Weak" }));
            Assert.That(question.HasNextHint, Is.True);
        }

        /// <summary>
        ///     Verifies that removing a pack deletes it with its progress, keeps shared questions and is remembered until restored.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task RemovedPacksDisappearWithTheirProgressUntilRestored()
        {
            var shared = Question(AlphaId, "Alpha");
            var store = new SqliteQuizStore(database);
            await store.InstallAsync(Pack(GamesPackId, shared));
            await store.InstallAsync(Pack(FavoritesPackId, shared));
            var session = await Open(store, GamesPackId);
            session.Questions[0].SubmitAnswer("Alpha");
            await store.SaveAsync(GamesPackId, session.Questions[0].CaptureProgress());

            await store.RemovePacksAsync(new[] { GamesPackId }, CancellationToken.None);

            var packs = await store.LoadPacksAsync(CancellationToken.None);
            Assert.That(packs.Select(pack => pack.Id), Is.EqualTo(new[] { FavoritesPackId }));
            Assert.That(await store.GetInstalledPackVersionAsync(GamesPackId, CancellationToken.None), Is.EqualTo(0));
            Assert.That((await store.LoadQuestionsAsync(FavoritesPackId, CancellationToken.None)).Single().Id, Is.EqualTo(AlphaId));
            Assert.That(await new SqliteQuizStore(database).LoadRemovedPackIdsAsync(CancellationToken.None), Is.EquivalentTo(new[] { GamesPackId }));

            await store.InstallAsync(Pack(GamesPackId, shared));
            Assert.That((await Open(store, GamesPackId)).Questions[0].IsSolved, Is.False);
            Assert.That(await store.RestoreRemovedPacksAsync(CancellationToken.None), Is.EqualTo(1));
            Assert.That(await store.LoadRemovedPackIdsAsync(CancellationToken.None), Is.Empty);
        }

        /// <summary>
        ///     Verifies metadata-only portable updates retain already installed media.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task MetadataOnlyRevisionPreservesExistingMediaReferences()
        {
            var token = CancellationToken.None;
            var source = new SqliteQuizStore(database);
            var update = Pack(GamesPackId, new QuestionData("Corrected Title", string.Empty, QuestionDifficulty.Easy, true, AlphaId, 2));
            update.Version = 2;
            await source.InstallAsync(update);
            var archive = Path.Combine(directory, "metadata.musicquiz");
            await source.ExportPackageAsync(GamesPackId, archive, false, token);

            var target = new SqliteQuizStore(Path.Combine(directory, "recipient", "musicmania.db"));
            var original = new QuestionData("Title", "resources://clip", QuestionDifficulty.Easy, true, AlphaId, 1, "resources://cover");
            await target.InstallAsync(Pack(GamesPackId, original));
            await target.ImportPackageAsync(archive, token);

            var installed = (await target.LoadQuestionsAsync(GamesPackId, token)).Single();
            Assert.That(installed.Revision, Is.EqualTo(2));
            Assert.That(installed.Solution, Is.EqualTo("Corrected Title"));
            Assert.That(installed.AudioResourceKey, Is.EqualTo(original.AudioResourceKey));
            Assert.That(installed.ImageResourceKey, Is.EqualTo(original.ImageResourceKey));
        }

        /// <summary>
        ///     Verifies an identity/revision conflict leaves the previous catalog intact.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task ConflictingDefinitionRollsBackTheEntireInstallation()
        {
            var store = new SqliteQuizStore(database);
            await store.InstallAsync(Pack(GamesPackId, Question(AlphaId, "Alpha")));
            var conflict = Pack(Guid.NewGuid(), Question(AlphaId, "Different"));
            Assert.ThrowsAsync<InvalidOperationException>(async () => await store.InstallAsync(conflict));
            Assert.That((await store.LoadPacksAsync(CancellationToken.None)).Select(pack => pack.Id), Is.EqualTo(new[] { GamesPackId }));
            Assert.That((await store.LoadQuestionsAsync(GamesPackId, CancellationToken.None))[0].Solution, Is.EqualTo("Alpha"));
        }

        /// <summary>
        ///     Verifies the portable media round-trip, without exposing local resource keys or personal progress.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task RoundTripsReleasedMediaWithoutLocalResourceKeysOrProgress()
        {
            var store = new SqliteQuizStore(database);
            var token = CancellationToken.None;
            var pixel = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZsAAAAASUVORK5CYII=");
            var assetId = Convert.ToHexString(SHA256.HashData(pixel)).ToLowerInvariant();
            var permitted = $"media://{assetId}";
            var released = new QuestionData("Alpha", string.Empty, QuestionDifficulty.Easy, true, AlphaId, imageResourceKey: permitted);
            var input = Path.Combine(directory, "input.musicquiz");
            using (var zip = ZipFile.Open(input, ZipArchiveMode.Create))
            {
                using (var writer = new StreamWriter(zip.CreateEntry("manifest.json").Open()))
                {
                    writer.Write(JsonConvert.SerializeObject(new
                    {
                        Format = 1,
                        Pack = Pack(GamesPackId, released),
                        Media = new[] { new { Id = assetId, Extension = ".png", Bytes = pixel.Length, License = "CC0-1.0", ExportAllowed = true } },
                    }));
                }

                using var media = zip.CreateEntry($"media/{assetId}.png").Open();
                media.Write(pixel);
            }

            await store.ImportPackageAsync(input, token);
            var restricted = new QuestionData("Beta", "resources://private-clip", QuestionDifficulty.Easy, true, BetaId);
            var update = Pack(GamesPackId, released, restricted);
            update.Version = 2;
            await store.InstallAsync(update, token);
            Assert.That(MediaContentHash.TryParse(assetId, out var hash), Is.True);
            Assert.That(File.Exists(await store.ResolveLocalPathAsync(hash, token)), Is.True);

            var state = (await Open(store, GamesPackId)).Questions.Single(item => item.Definition.Id == AlphaId);
            state.SubmitAnswer("Alpha");
            await store.SaveAsync(GamesPackId, state.CaptureProgress());

            var export = Path.Combine(directory, "games.musicquiz");
            await store.ExportPackageAsync(GamesPackId, export, true, token);
            using (var zip = ZipFile.OpenRead(export))
            {
                Assert.That(zip.Entries.Count, Is.EqualTo(2));
                Assert.That(zip.Entries.Any(entry => entry.Name == assetId + ".png"), Is.True);
            }

            var target = new SqliteQuizStore(Path.Combine(directory, "fresh", "musicmania.db"));
            var metadataOnly = Path.Combine(directory, "metadata.musicquiz");
            await store.ExportPackageAsync(GamesPackId, metadataOnly, false, token);
            await target.ImportPackageAsync(metadataOnly, token);
            Assert.That((await target.LoadQuestionsAsync(GamesPackId, token)).All(item => item.ImageResourceKey == string.Empty));
            await target.ImportPackageAsync(export, token);
            await target.ImportPackageAsync(export, token);
            var definitions = await target.LoadQuestionsAsync(GamesPackId, token);
            Assert.That(definitions.Single(item => item.Id == AlphaId).ImageResourceKey, Is.EqualTo(permitted));
            Assert.That(definitions.Single(item => item.Id == BetaId).AudioResourceKey, Is.Empty);
            Assert.That(await File.ReadAllBytesAsync((await target.ResolveLocalPathAsync(hash, token))!), Is.EqualTo(pixel));
            Assert.That(Directory.GetFiles(Path.Combine(directory, "fresh", "Media")), Has.Length.EqualTo(1));
            Assert.That((await Open(target, GamesPackId)).Questions.All(item => !item.IsSolved));
        }

        /// <summary>
        ///     Verifies validation rejects untrusted or conflicting archives without altering installed definitions.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task RejectsInvalidPackageAndConflictingMembershipWithoutChangingCatalog()
        {
            var store = new SqliteQuizStore(database);
            await store.InstallAsync(Pack(GamesPackId, Question(AlphaId, "Alpha")));
            var file = Path.Combine(directory, "incomplete.musicquiz");
            await store.ExportPackageAsync(GamesPackId, file, false, CancellationToken.None);
            using (var zip = ZipFile.Open(file, ZipArchiveMode.Update))
            {
                zip.CreateEntry("unlisted.dat");
            }

            var target = new SqliteQuizStore(Path.Combine(directory, "fresh", "musicmania.db"));
            Assert.ThrowsAsync<InvalidDataException>(async () => await target.ImportPackageAsync(file, CancellationToken.None));
            Assert.That(await target.LoadPacksAsync(CancellationToken.None), Is.Empty);
            Assert.ThrowsAsync<InvalidOperationException>(async () => await store.InstallAsync(Pack(GamesPackId, Question(BetaId, "Beta"))));
            Assert.That((await store.LoadQuestionsAsync(GamesPackId, CancellationToken.None)).Single().Id, Is.EqualTo(AlphaId));
        }

        /// <summary>
        ///     Verifies an export with an oversized manifest is rejected before the target file is published.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task RejectsExportWithOversizedManifest()
        {
            var store = new SqliteQuizStore(database);
            var pack = Pack(GamesPackId, Question(AlphaId, "Alpha"));
            pack.Description = new string('x', 4 * 1024 * 1024);
            await store.InstallAsync(pack);
            var target = Path.Combine(directory, "oversized.musicquiz");

            Assert.ThrowsAsync<InvalidDataException>(() =>
                store.ExportPackageAsync(pack.Id, target, false, CancellationToken.None));
            Assert.That(File.Exists(target), Is.False);
            Assert.That(Directory.EnumerateFiles(directory, "*.tmp"), Is.Empty);
        }

        /// <summary>
        ///     Verifies approved web clip metadata is resolved using stable identifiers and versioned updates.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task StoresAuthorizedWebClipsByStableIdentifierAndVersion()
        {
            var store = new SqliteQuizStore(database);
            var token = CancellationToken.None;
            var locator = new Uri("https://example.test/clip.mp3");
            var clipId = Guid.NewGuid();
            await store.RegisterWebClipAsync(clipId, 1, locator, "Author", "CC0-1.0", false, token);
            await store.RegisterWebClipAsync(clipId, 2, locator, "Author", "CC0-1.0", true, token);
            await store.RegisterWebClipAsync(clipId, 1, locator, "Author", "CC0-1.0", false, token);
            var replacement = new Uri("https://example.test/replacement.mp3");
            Assert.ThrowsAsync<InvalidOperationException>(() =>
                store.RegisterWebClipAsync(clipId, 2, replacement, "Author", "CC0-1.0", true, token));
            Assert.That(await store.ResolveWebClipAsync(clipId, token), Is.EqualTo((locator, 2, true)));
            await store.RegisterWebClipAsync(clipId, 3, replacement, "Author", "CC0-1.0", true, token);
            Assert.That(await store.ResolveWebClipAsync(clipId, token), Is.EqualTo((replacement, 3, true)));
            Assert.ThrowsAsync<InvalidDataException>(async () => await store.RegisterWebClipAsync(Guid.NewGuid(),
                1, locator, string.Empty, string.Empty, true, token));
        }

        /// <summary>
        ///     Measures query and write operations for a synthetic thousand-question catalog; does not assert hardware-specific latency.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task MeasuresCatalogOpenAndSingleProgressWriteWithOneThousandQuestions()
        {
            var store = new SqliteQuizStore(database);
            var all = Enumerable.Range(1, 1000).Select(number => new QuestionData(
                $"Song {number}", "resources://shared-test-clip",
                (QuestionDifficulty)((number % 3) + 1), true, Guid.NewGuid())).ToArray();
            await store.InstallAsync(Pack(AllPackId, all));
            await store.InstallAsync(Pack(SubsetPackId, all.Take(300).ToArray()));
            store = new SqliteQuizStore(database);
            var timer = Stopwatch.StartNew();
            var summaries = await store.LoadPacksAsync(CancellationToken.None);
            var catalogTime = timer.Elapsed.TotalMilliseconds;

            timer.Restart();
            var session = await Open(store, AllPackId);
            var firstOpen = timer.Elapsed.TotalMilliseconds;
            var item = session.Questions[0];
            item.SubmitAnswer(item.Definition.Solution);
            timer.Restart();
            await store.SaveAsync(AllPackId, item.CaptureProgress());
            var answerWrite = timer.Elapsed.TotalMilliseconds;

            timer.Restart();
            var reopened = await Open(store, AllPackId);
            TestContext.Out.WriteLine($"Catalog {catalogTime:F1} ms, first open {firstOpen:F1} ms, " +
                $"progress commit {answerWrite:F1} ms, reopen {timer.Elapsed.TotalMilliseconds:F1} ms.");
            Assert.That(summaries.Single(pack => pack.Id == AllPackId).QuestionCount, Is.EqualTo(1000));
            Assert.That(summaries.Single(pack => pack.Id == SubsetPackId).QuestionCount, Is.EqualTo(300));
            Assert.That(reopened.Questions[0].IsSolved, Is.True);
        }

        /// <summary>
        ///     Verifies failed writes remain retryable and coalescing preserves the newest snapshot.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task ProgressQueueRetainsFailedWritesAndRetriesTheLatestState()
        {
            var store = new RetryStore();
            var queue = new ProgressWriteQueue(store);
            var first = new QuestionProgress(AlphaId, 1, 1, "First", AnswerResult.Close, false, 0);
            var latest = new QuestionProgress(AlphaId, 1, 1, "Latest", AnswerResult.Correct, true, 1);
            queue.Enqueue(GamesPackId, first);
            Assert.ThrowsAsync<IOException>(async () => await queue.FlushAsync());

            queue.Enqueue(GamesPackId, latest);
            await Task.WhenAll(queue.FlushAsync(), queue.FlushAsync());
            Assert.That(store.Saved, Is.EqualTo(latest));
            Assert.That(store.Attempts, Is.EqualTo(2));
        }

        private static QuestionData Question(Guid id, string solution) =>
            new(solution, string.Empty, QuestionDifficulty.Easy, true, id);

        private static QuestionPack Pack(Guid id, params QuestionData[] questions) =>
            new() { Id = id, Name = "Test pack", Questions = questions };

        private static Task<QuizSession> Open(SqliteQuizStore store, Guid packId) =>
            store.OpenAsync(packId, CancellationToken.None);

        /// <summary>
        ///     Simulates an initial persistence failure to exercise the retry queue.
        /// </summary>
        private sealed class RetryStore : IQuizProgressStore
        {
            /// <summary>
            ///     Gets the number of attempted writes.
            /// </summary>
            public int Attempts { get; private set; }

            /// <summary>
            ///     Gets the last successfully saved snapshot, if any.
            /// </summary>
            public QuestionProgress? Saved { get; private set; }

            /// <inheritdoc />
            public Task<QuizSession> OpenAsync(Guid packId, CancellationToken cancellationToken) =>
                throw new NotSupportedException();

            /// <inheritdoc />
            public Task SaveAsync(Guid packId, QuestionProgress progress)
            {
                if (++Attempts == 1)
                {
                    throw new IOException("Synthetic write failure.");
                }

                Saved = progress;
                return Task.CompletedTask;
            }

            /// <inheritdoc />
            public Task ResetAsync(Guid packId, CancellationToken cancellationToken) =>
                throw new NotSupportedException();
        }
    }
}
