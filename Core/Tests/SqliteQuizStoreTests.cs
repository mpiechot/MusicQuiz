using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Musicmania.Questions;
using Musicmania.Sqlite;
using NUnit.Framework;

namespace Musicmania.Core.Tests
{
    /// <summary>
    ///     Exercises the real SQLite adapter using isolated temporary files and synthetic media.
    /// </summary>
    [TestFixture]
    public sealed class SqliteQuizStoreTests
    {
        private const string LocalProfileId = "local";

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
            var a = Question("a", "Alpha");
            a.Tipps.Add("First hint");
            var b = Question("b", "Beta");
            var store = new SqliteQuizStore(database);
            await store.InstallAsync(Pack("games", a, b));
            await store.InstallAsync(Pack("favorites", a));

            var original = await Open(store, "player", "games");
            var answered = original.Questions.Single(item => item.Definition.Id == "a");
            answered.SubmitAnswer("Alpha");
            answered.SubmitAnswer("Another answer");
            answered.RevealHint();
            await store.SaveAsync("player", "games", answered.CaptureProgress());

            var reopened = new SqliteQuizStore(database);
            var restored = await Open(reopened, "player", "games");
            var question = restored.Questions.Single(item => item.Definition.Id == "a");
            Assert.That(restored.Questions.Select(item => item.Definition.Id),
                Is.EqualTo(original.Questions.Select(item => item.Definition.Id)));
            Assert.That(question.Answer, Is.EqualTo("Another answer"));
            Assert.That(question.Result, Is.EqualTo(AnswerResult.Incorrect));
            Assert.That(question.IsSolved, Is.True);
            Assert.That(question.CurrentHint, Is.EqualTo("First hint"));
            Assert.That((await Open(reopened, "other", "games")).Questions.All(item => !item.IsSolved), Is.True);
            Assert.That((await Open(reopened, "player", "favorites")).Questions[0].IsSolved, Is.False);
        }

        /// <summary>
        ///     Verifies version updates append only new positions and reset removes the stored session.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task UpdatesPreserveNumbersAndAppendNewQuestionsThenResetRemovesProgress()
        {
            var a = Question("a", "Alpha");
            var b = Question("b", "Beta");
            var c = Question("c", "Gamma");
            var store = new SqliteQuizStore(database);
            await store.InstallAsync(Pack("games", a, b));
            var first = await Open(store, "local", "games");
            var oldNumber = first.Questions.Single(item => item.Definition.Id == "b").Number;
            var update = Pack("games", b, c);
            update.Version = 2;
            await store.InstallAsync(update);

            var afterUpdate = await Open(store, "local", "games");
            Assert.That(afterUpdate.Questions.Select(item => item.Number), Is.EqualTo(new[] { oldNumber, 3 }));
            await store.ResetAsync("local", "games", CancellationToken.None);
            var reset = await Open(store, "local", "games");
            Assert.That(reset.Questions.Select(item => item.Number), Is.EqualTo(new[] { 1, 2 }));
        }

        /// <summary>
        ///     Verifies the backup and one-time legacy migration marker.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task LegacyImportPreservesBackupAndOnlyImportsOnce()
        {
            var old = Path.Combine(directory, "saves");
            var backup = Path.Combine(directory, "backup");
            Directory.CreateDirectory(old);
            const string raw = """
                {"questionSaves":[{"categoryTags":1,"position":4,"lastAnswer":"Mario Kart","tippcount":3}]}
                """;
            await File.WriteAllTextAsync(Path.Combine(old, "Mario Kart.json"), raw);
            var a = Question("a", "Mario Kart 64");
            a.Tipps.Add("One hint");

            var store = new SqliteQuizStore(database);
            var pack = Pack("games", a);
            await store.ImportBuiltInAsync(pack, old, backup, CancellationToken.None);
            Assert.That(await File.ReadAllTextAsync(Path.Combine(backup, "Mario Kart.json")), Is.EqualTo(raw));
            var restored = (await Open(store, "local", "games")).Questions.Single();
            Assert.That(restored.Number, Is.EqualTo(5));
            Assert.That(restored.IsSolved, Is.True);
            Assert.That(restored.CaptureProgress().Hints, Is.EqualTo(1));
            await store.ResetAsync("local", "games", CancellationToken.None);
            await store.ImportBuiltInAsync(pack, old, backup, CancellationToken.None);
            Assert.That((await Open(store, "local", "games")).Questions[0].Answer, Is.Empty);
        }

        /// <summary>
        ///     Verifies a newer built-in catalog preserves the migrated progress while adding questions.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task NewBundledVersionKeepsLegacyProgressAndInstallsNewQuestions()
        {
            var token = CancellationToken.None;
            var old = Path.Combine(directory, "saves");
            var backup = Path.Combine(directory, "backup");
            Directory.CreateDirectory(old);
            await File.WriteAllTextAsync(Path.Combine(old, "Alpha.json"), """
                {"questionSaves":[{"categoryTags":1,"position":4,"lastAnswer":"Alpha","tippcount":0}]}
                """);

            var original = Question("a", "Alpha");
            var store = new SqliteQuizStore(database);
            await store.ImportBuiltInAsync(Pack("games", original), old, backup, token);
            Assert.That(await store.IsBuiltInCurrentAsync("games", 1, token), Is.True);
            Assert.That(await store.IsBuiltInCurrentAsync("games", 2, token), Is.False);

            var update = Pack("games", original, Question("b", "Beta"));
            update.Version = 2;
            await store.ImportBuiltInAsync(update, old, backup, token);
            Assert.That(await store.IsBuiltInCurrentAsync("games", 2, token), Is.True);
            var session = await Open(store, LocalProfileId, "games");
            Assert.That(session.Questions.Select(question => question.Number), Is.EqualTo(new[] { 5, 6 }));
            Assert.That(session.Questions[0].IsSolved, Is.True);
            Assert.That(await store.IsBuiltInCurrentAsync("games", 1, token), Is.True);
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
            var update = Pack("games", new QuestionData("Corrected Title", string.Empty, QuestionDifficulty.Easy, true, "one", 2));
            update.Version = 2;
            await source.InstallAsync(update);
            var archive = Path.Combine(directory, "metadata.musicquiz");
            await source.ExportPackageAsync("games", archive, false, token);

            var target = new SqliteQuizStore(Path.Combine(directory, "recipient", "musicmania.db"));
            var original = new QuestionData("Title", "resources://clip", QuestionDifficulty.Easy, true, "one", 1, "resources://cover");
            await target.InstallAsync(Pack("games", original));
            await target.ImportPackageAsync(archive, token);

            var installed = (await target.LoadQuestionsAsync("games", token)).Single();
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
            await store.InstallAsync(Pack("games", Question("a", "Alpha")));
            var conflict = Pack("new-pack", Question("a", "Different"));
            Assert.ThrowsAsync<InvalidOperationException>(async () => await store.InstallAsync(conflict));
            Assert.That((await store.LoadCategoriesAsync(CancellationToken.None)).Select(pack => pack.Id), Is.EqualTo(new[] { "games" }));
            Assert.That((await store.LoadQuestionsAsync("games", CancellationToken.None))[0].Solution, Is.EqualTo("Alpha"));
        }

        /// <summary>
        ///     Verifies authorized media export, standalone imported clips and exclusion of personal progress.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task ExportsOnlyReleasedClipsAndRoundTripsDefinitionsWithoutProgress()
        {
            var ffmpeg = Environment.GetEnvironmentVariable("MUSICMANIA_FFMPEG");
            if (string.IsNullOrWhiteSpace(ffmpeg))
            {
                Assert.Ignore("Set MUSICMANIA_FFMPEG to run the local clip integration test.");
            }

            var source = Path.Combine(directory, "tone.wav");
            WriteTone(source);
            var original = await File.ReadAllBytesAsync(source);
            var store = new SqliteQuizStore(database);
            var token = CancellationToken.None;
            var duration = TimeSpan.FromMilliseconds(250);
            var permitted = await store.ImportClipAsync(source, TimeSpan.FromMilliseconds(400), duration, ffmpeg!,
                "Synthetic test tone", "CC0-1.0", true, token);
            var duplicate = await store.ImportClipAsync(source, TimeSpan.FromMilliseconds(400), duration, ffmpeg!,
                "Synthetic test tone", "CC0-1.0", true, token);
            var privateClip = await store.ImportClipAsync(source, TimeSpan.Zero, duration, ffmpeg!,
                "Synthetic test tone", string.Empty, true, token);
            Assert.That(await File.ReadAllBytesAsync(source), Is.EqualTo(original));
            Assert.That(duplicate, Is.EqualTo(permitted));
            Assert.That(Directory.GetFiles(Path.Combine(directory, "Media")), Has.Length.EqualTo(2));
            File.Delete(source);
            Assert.That(File.Exists(await store.ResolveMediaAsync(permitted["media://".Length..], token)), Is.True);

            var released = new QuestionData("Alpha", permitted, QuestionDifficulty.Easy, true, "one");
            var restricted = new QuestionData("Beta", privateClip, QuestionDifficulty.Easy, true, "two");
            await store.InstallAsync(Pack("games", released, restricted));
            var state = (await Open(store, LocalProfileId, "games")).Questions.Single(item => item.Definition.Id == "one");
            state.SubmitAnswer("Alpha");
            await store.SaveAsync(LocalProfileId, "games", state.CaptureProgress());

            var export = Path.Combine(directory, "games.musicquiz");
            await store.ExportPackageAsync("games", export, true, token);
            using (var zip = ZipFile.OpenRead(export))
            {
                Assert.That(zip.Entries.Count, Is.EqualTo(2));
                Assert.That(zip.Entries.Any(entry => entry.Name == permitted["media://".Length..] + ".mp3"), Is.True);
            }

            var target = new SqliteQuizStore(Path.Combine(directory, "fresh", "musicmania.db"));
            var metadataOnly = Path.Combine(directory, "metadata.musicquiz");
            await store.ExportPackageAsync("games", metadataOnly, false, token);
            await target.ImportPackageAsync(metadataOnly, token);
            Assert.That((await target.LoadQuestionsAsync("games", token)).All(item => item.AudioResourceKey == string.Empty));
            await target.ImportPackageAsync(export, token);
            await target.ImportPackageAsync(export, token);
            var definitions = await target.LoadQuestionsAsync("games", token);
            Assert.That(definitions.Single(item => item.Id == "one").AudioResourceKey, Is.EqualTo(permitted));
            Assert.That(definitions.Single(item => item.Id == "two").AudioResourceKey, Is.Empty);
            Assert.That(File.Exists(await target.ResolveMediaAsync(permitted["media://".Length..], token)), Is.True);
            Assert.That((await Open(target, LocalProfileId, "games")).Questions.All(item => !item.IsSolved));
        }

        /// <summary>
        ///     Verifies validation rejects untrusted or conflicting archives without altering installed definitions.
        /// </summary>
        /// <returns>The asynchronous test operation.</returns>
        [Test]
        public async Task RejectsInvalidPackageAndConflictingMembershipWithoutChangingCatalog()
        {
            var store = new SqliteQuizStore(database);
            await store.InstallAsync(Pack("games", Question("one", "Alpha")));
            var file = Path.Combine(directory, "incomplete.musicquiz");
            await store.ExportPackageAsync("games", file, false, CancellationToken.None);
            using (var zip = ZipFile.Open(file, ZipArchiveMode.Update))
            {
                zip.CreateEntry("unlisted.dat");
            }

            var target = new SqliteQuizStore(Path.Combine(directory, "fresh", "musicmania.db"));
            Assert.ThrowsAsync<InvalidDataException>(async () => await target.ImportPackageAsync(file, CancellationToken.None));
            Assert.That(await target.LoadCategoriesAsync(CancellationToken.None), Is.Empty);
            Assert.ThrowsAsync<InvalidOperationException>(async () => await store.InstallAsync(Pack("games", Question("two", "Beta"))));
            Assert.That((await store.LoadQuestionsAsync("games", CancellationToken.None)).Single().Id, Is.EqualTo("one"));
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
            await store.RegisterWebClipAsync("intro", 1, locator, "Author", "CC0-1.0", false, token);
            await store.RegisterWebClipAsync("intro", 2, locator, "Author", "CC0-1.0", true, token);
            await store.RegisterWebClipAsync("intro", 1, locator, "Author", "CC0-1.0", false, token);
            Assert.That(await store.ResolveWebClipAsync("intro", token), Is.EqualTo((locator, 2, true)));
            Assert.ThrowsAsync<InvalidDataException>(async () => await store.RegisterWebClipAsync("not-authorized",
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
                (QuestionDifficulty)((number % 3) + 1), true, $"question-{number}")).ToArray();
            await store.InstallAsync(Pack("all", all));
            await store.InstallAsync(Pack("subset", all.Take(300).ToArray()));
            store = new SqliteQuizStore(database);
            var timer = Stopwatch.StartNew();
            var summaries = await store.LoadCategoriesAsync(CancellationToken.None);
            var catalogTime = timer.Elapsed.TotalMilliseconds;

            timer.Restart();
            var session = await Open(store, LocalProfileId, "all");
            var firstOpen = timer.Elapsed.TotalMilliseconds;
            var item = session.Questions[0];
            item.SubmitAnswer(item.Definition.Solution);
            timer.Restart();
            await store.SaveAsync(LocalProfileId, "all", item.CaptureProgress());
            var answerWrite = timer.Elapsed.TotalMilliseconds;

            timer.Restart();
            var reopened = await Open(store, LocalProfileId, "all");
            TestContext.Out.WriteLine($"Catalog {catalogTime:F1} ms, first open {firstOpen:F1} ms, " +
                $"progress commit {answerWrite:F1} ms, reopen {timer.Elapsed.TotalMilliseconds:F1} ms.");
            Assert.That(summaries.Select(pack => pack.QuestionCount), Is.EqualTo(new[] { 1000, 300 }));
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
            var queue = new ProgressWriteQueue(store, "local");
            var first = new QuestionProgress("one", 1, 1, "First", AnswerResult.Close, false, 0);
            var latest = new QuestionProgress("one", 1, 1, "Latest", AnswerResult.Correct, true, 1);
            queue.Enqueue("games", first);
            Assert.ThrowsAsync<IOException>(async () => await queue.FlushAsync());

            queue.Enqueue("games", latest);
            await Task.WhenAll(queue.FlushAsync(), queue.FlushAsync());
            Assert.That(store.Saved, Is.EqualTo(latest));
            Assert.That(store.Attempts, Is.EqualTo(2));
        }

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
            public Task<QuizSession> OpenAsync(string profileId, string packId, CancellationToken cancellationToken) =>
                throw new NotSupportedException();

            /// <inheritdoc />
            public Task SaveAsync(string profileId, string packId, QuestionProgress progress)
            {
                if (++Attempts == 1)
                {
                    throw new IOException("Synthetic write failure.");
                }

                Saved = progress;
                return Task.CompletedTask;
            }

            /// <inheritdoc />
            public Task ResetAsync(string profileId, string packId, CancellationToken cancellationToken) =>
                throw new NotSupportedException();
        }

        /// <summary>
        ///     Writes a short deterministic PCM tone used for media round-trip tests.
        /// </summary>
        /// <param name="path">The generated WAV file path.</param>
        private static void WriteTone(string path)
        {
            const int sampleRate = 16000;
            const int dataBytes = sampleRate * sizeof(short);
            using var writer = new BinaryWriter(File.Create(path));
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataBytes);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(sampleRate);
            writer.Write(sampleRate * sizeof(short));
            writer.Write((short)sizeof(short));
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataBytes);
            for (var index = 0; index < sampleRate; index++)
            {
                var frequency = index < sampleRate / 3 ? 440 : 880;
                writer.Write((short)(Math.Sin(index * 2 * Math.PI * frequency / sampleRate) * 8192));
            }
        }

        private static QuestionData Question(string id, string solution) =>
            new(solution, string.Empty, QuestionDifficulty.Easy, true, id);

        private static QuestionPack Pack(string id, params QuestionData[] questions) =>
            new() { Id = id, Name = id, Questions = questions };

        private static Task<QuizSession> Open(SqliteQuizStore store, string profile, string pack) =>
            store.OpenAsync(profile, pack, CancellationToken.None);
    }
}
