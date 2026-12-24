#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Sqlite;
using Musicmania.Ui.Screens;
using Musicmania.Ui.Screens.MainMenu;
using NUnit.Framework;
using Unity.Localization;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace Musicmania.Tests
{
    /// <summary>
    ///     Exercises the Unity navigation, durable progress and resource ownership through Play Mode.
    /// </summary>
    public sealed class AppNavigationTests
    {
        private const string FirstKey = "test/musicmania/first";
        private const string SecondKey = "test/musicmania/second";

        private ResourceLocationMap? locator;
        private ClipProvider? clips;
        private string? storageRoot;

        /// <summary>
        ///     Selects German so that the text assertions do not depend on the language of the test machine.
        /// </summary>
        [SetUp]
        public void SelectGerman()
        {
            var settings = LocalizationSettings.Instance;
            Assert.That(settings, Is.Not.Null);
            LocalizationSettings.SelectedLocale = settings!.GetLocale(new LocaleIdentifier("de"));
        }

        /// <summary>
        ///     Verifies normal startup installs the bundled question pack.
        /// </summary>
        /// <returns>The Unity test coroutine.</returns>
        [UnityTest]
        public IEnumerator AppLoadInstallsTheBundledGamesPack()
        {
            var root = Path.Combine(Path.GetTempPath(), "musicmania-unity-" + Guid.NewGuid().ToString("N"));
            storageRoot = root;
            var db = new SqliteQuizStore(Path.Combine(root, "musicmania.db"));
            using (LifetimeScope.Enqueue(builder => builder.RegisterInstance(db)))
            {
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive);
            }

            yield return WaitFor(() => FindPack("Games", 0, 103) != null);
            Assert.That(Object.FindAnyObjectByType<AudioPlayer>().GetComponent<AudioSource>().clip, Is.Null);
        }

        /// <summary>
        ///     Verifies pack paging and keeps the quiz controls in view when the panel changes size.
        /// </summary>
        /// <returns>The Unity test coroutine.</returns>
        [UnityTest]
        public IEnumerator PhoneViewportsKeepTheQuizAndPackControlsInBounds()
        {
            storageRoot = Path.Combine(Path.GetTempPath(), "musicmania-unity-" + Guid.NewGuid().ToString("N"));
            var db = new SqliteQuizStore(Path.Combine(storageRoot, "musicmania.db"));
            var questions = Enumerable.Range(1, 5).Select(number =>
            {
                var question = new QuestionData($"Song {number}", string.Empty, QuestionDifficulty.Easy, true, Guid.NewGuid());
                question.Tipps.Add("Ein erster Tipp mit einem langen Satz, der auf einem schmalen Bildschirm umbricht.");
                question.Tipps.Add("Ein zweiter Tipp mit zusätzlichen Informationen zur gesuchten Lösung.");
                question.Tipps.Add("Ein dritter Tipp, der auch bei geringem Platz vollständig erreichbar bleiben soll.");
                return question;
            }).ToArray();
            yield return db.InstallAsync(new QuestionPack { Id = Guid.NewGuid(), Name = "Games", Questions = questions }).AsUniTask().ToCoroutine();
            foreach (var name in new[] { "Pack A", "Pack B", "Pack C" })
            {
                var question = new QuestionData(name, string.Empty, QuestionDifficulty.Easy, true, Guid.NewGuid());
                yield return db.InstallAsync(new QuestionPack { Id = Guid.NewGuid(), Name = name, Questions = new[] { question } }).AsUniTask().ToCoroutine();
            }

            using (UseTestPack(db))
            {
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive);
            }

            yield return WaitFor(() => FindPack("Games", 0, 5) != null);
            var menu = FindRoot<MainScreen>()!;
            var panel = Object.FindAnyObjectByType<MainScreen>().GetComponent<UIDocument>().panelSettings;
            var previousTarget = panel.targetTexture;
            var previousScale = panel.scale;
            RenderTexture? texture = null;
            try
            {
                panel.scale = 1f;
                texture = new RenderTexture(760, 340, 0);
                panel.targetTexture = texture;
                yield return WaitFor(() => Mathf.Abs(menu.layout.width - 760f) < 1f);
                var nextPackPage = menu.Q<Button>("nextPackPage");
                AssertInside(menu, nextPackPage);
                var selectionBar = menu.Q("selectionBar");
                selectionBar.AddToClassList("visible");
                yield return null;
                AssertInside(menu, menu.Q("removeSelected"));
                AssertInside(menu, nextPackPage);
                selectionBar.RemoveFromClassList("visible");
                Assert.That(menu.Query(className: "pack-card").ToList().Count(card => card.resolvedStyle.display == DisplayStyle.Flex), Is.EqualTo(3));
                Click(nextPackPage);
                yield return null;
                Assert.That(menu.Q<Label>("packPage").text, Is.EqualTo("2 / 2"));
                Assert.That(FindPack("Pack C", 0, 1)!.parent.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                Click(menu.Q<Button>("previousPackPage"));
                yield return null;
                AssertInside(menu, FindPack("Games", 0, 5)!);
                Click(FindPack("Games", 0, 5)!);

                yield return WaitFor(() => FindRecord(1) != null);
                var quiz = FindRoot<QuizScreen>()!;
                Click(FindRecord(1)!);
                Click(quiz.Q<Button>("hint"));
                Click(quiz.Q<Button>("nextHint"));
                Click(quiz.Q<Button>("nextHint"));
                Assert.That(HintTexts(quiz), Has.Length.EqualTo(3));
                quiz.Q<Button>("nextAction").style.display = DisplayStyle.Flex;
                var skipDifficulty = quiz.Q<Button>("skipDifficulty");
                skipDifficulty.style.display = DisplayStyle.Flex;
                var skipLabel = new Label("Weiter zu Sehr schwer");
                skipLabel.AddToClassList("round-action-label");
                skipDifficulty.Add(skipLabel);

                foreach (var size in new[] { new Vector2Int(760, 340), new Vector2Int(360, 640), new Vector2Int(960, 720), new Vector2Int(360, 320) })
                {
                    var old = texture;
                    texture = new RenderTexture(size.x, size.y, 0);
                    panel.targetTexture = texture;
                    Object.Destroy(old);
                    yield return WaitFor(() => Mathf.Abs(quiz.layout.width - size.x) < 1f && Mathf.Abs(quiz.layout.height - size.y) < 1f);
                    yield return null;
                    foreach (var name in new[] { "exit", "settings", "previousRound", "nextRound", "nextAction", "skipDifficulty", "answer", "mic", "submit", "hint", "nextHint" })
                    {
                        AssertInside(quiz, quiz.Q(name));
                    }

                    var staff = quiz.Q("staffArea");
                    Assert.That(staff.layout.height, Is.GreaterThan(0f), $"Staff in {size} with answer box {quiz.Q("answerBox").layout}");
                    foreach (var record in quiz.Query<Button>(className: "question").ToList())
                    {
                        AssertInside(staff, record);
                        Assert.That(record.layout.height, Is.GreaterThanOrEqualTo(44f), size.ToString());
                        Assert.That(record.Q(className: "vinyl-wrap").layout.width, Is.GreaterThanOrEqualTo(32f), size.ToString());
                    }
                }
            }
            finally
            {
                panel.targetTexture = previousTarget;
                panel.scale = previousScale;
                Object.Destroy(texture);
            }
        }

        /// <summary>
        ///     Verifies the restored answer and hint through the actual app entry scene.
        /// </summary>
        /// <returns>The Unity test coroutine.</returns>
        [UnityTest]
        public IEnumerator AppLoadRestoresSavedAnswerAndHintAfterSceneRestart()
        {
            var root = Path.Combine(Path.GetTempPath(), "musicmania-unity-" + Guid.NewGuid().ToString("N"));
            storageRoot = root;
            var path = Path.Combine(root, "musicmania.db");
            var db = new SqliteQuizStore(path);
            var question = new QuestionData("Song One", string.Empty, QuestionDifficulty.Easy, true, Guid.NewGuid());
            question.Tipps.Add("A saved hint");
            var install = db.InstallAsync(new QuestionPack
            {
                Id = Guid.NewGuid(),
                Name = "Games",
                Questions = new[] { question },
            });
            yield return install.AsUniTask().ToCoroutine();
            using (UseTestPack(db))
            {
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive);
            }

            yield return WaitFor(() => FindPack("Games", 0, 1) != null);
            Assert.That(SceneManager.GetSceneByName("CategorieScene").isLoaded, Is.True);
            Click(FindPack("Games", 0, 1)!);
            yield return WaitFor(() => FindRecord(1) != null);
            Click(FindRecord(1)!);
            var quiz = FindRoot<QuizScreen>()!;
            quiz.Q<TextField>("answer").value = "Song One";
            Click(quiz.Q<Button>("submit"));
            Click(quiz.Q<Button>("hint"));
            Click(quiz.Q<Button>("exit"));
            yield return WaitFor(() => FindPack("Games", 1, 1) != null);

            yield return SceneManager.UnloadSceneAsync("CategorieScene");
            yield return SceneManager.UnloadSceneAsync("AppLoad");
            using (UseTestPack(new SqliteQuizStore(path)))
            {
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive);
            }

            yield return WaitFor(() => FindPack("Games", 1, 1) != null);
            Click(FindPack("Games", 1, 1)!);
            yield return WaitFor(() => FindRecord(1) != null);
            Click(FindRecord(1)!);
            quiz = FindRoot<QuizScreen>()!;
            Assert.That(quiz.Q<TextField>("answer").value, Is.EqualTo("Song One"));
            Assert.That(FindRecord(1)!.ClassListContains("correct"), Is.True);
            Assert.That(quiz.Q<TextField>("answer").enabledSelf, Is.False);
            Assert.That(HintTexts(quiz), Is.EqualTo(new[] { "A saved hint" }));
        }

        /// <summary>
        ///     Verifies a reopened pack sees shared question updates while keeping answers, numbering and audio.
        /// </summary>
        /// <returns>The Unity test coroutine.</returns>
        [UnityTest]
        public IEnumerator ReopensTheQuizWithUpdatedSharedQuestionsAndSavedProgress()
        {
            yield return RegisterTestClips();

            var root = Path.Combine(Path.GetTempPath(), "musicmania-unity-" + Guid.NewGuid().ToString("N"));
            storageRoot = root;
            var db = new SqliteQuizStore(Path.Combine(root, "musicmania.db"));
            var first = new QuestionData("Song One", $"addressables://{FirstKey}", QuestionDifficulty.Easy, false, Guid.NewGuid());
            var second = new QuestionData("Song Two", $"addressables://{SecondKey}", QuestionDifficulty.Easy, true, Guid.NewGuid());
            second.Tipps.Add("Second hint");
            yield return db.InstallAsync(new QuestionPack
            {
                Id = Guid.NewGuid(),
                Name = "Games",
                Questions = new[] { first, second },
            }).AsUniTask().ToCoroutine();
            using (UseTestPack(db))
            {
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive);
            }

            yield return WaitFor(() => FindPack("Games", 0, 2) != null);
            var menu = FindRoot<MainScreen>()!;
            Assert.That(menu.Q(className: "sleeve"), Is.Not.Null);

            Click(FindPack("Games", 0, 2)!);
            yield return WaitFor(() => FindRecord(1) != null);
            var quiz = FindRoot<QuizScreen>()!;
            Assert.That(menu.style.display.value, Is.EqualTo(DisplayStyle.None));
            var answerRequirement = quiz.Q<Label>("answerRequirement");
            Assert.That(answerRequirement.style.display.value, Is.EqualTo(DisplayStyle.None));
            var source = Object.FindAnyObjectByType<AudioPlayer>().GetComponent<AudioSource>();
            var testClips = clips!;

            // Questions of one difficulty are shuffled, so find out which number plays which clip.
            Click(FindRecord(1)!);
            yield return WaitFor(() => source.clip != null);
            var firstNumber = source.clip == testClips.First ? 1 : 2;
            var secondNumber = 3 - firstNumber;
            if (firstNumber != 1)
            {
                Click(FindRecord(firstNumber)!);
                yield return WaitFor(() => source.clip == testClips.First);
            }

            Assert.That(answerRequirement.text, Is.EqualTo("Name der Reihe reicht"));
            Click(FindRecord(secondNumber)!);
            yield return WaitFor(() => source.clip == testClips.Second);
            Assert.That(answerRequirement.text, Is.EqualTo("Exakter Titel erforderlich"));
            Assert.That(testClips.Released, Does.Contain(FirstKey));

            quiz.Q<TextField>("answer").value = "Song Two";
            Click(quiz.Q<Button>("submit"));
            Assert.That(FindRecord(secondNumber)!.ClassListContains("correct"), Is.True);
            Assert.That(source.clip, Is.Null, "A correct answer stops the clip.");
            Click(quiz.Q<Button>("hint"));
            Assert.That(HintTexts(quiz), Is.EqualTo(new[] { "Second hint" }));

            Click(quiz.Q<Button>("exit"));
            Assert.That(menu.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(source.clip, Is.Null);
            Assert.That(testClips.Released, Does.Contain(SecondKey));

            var updated = new QuestionData("Song Two", $"addressables://{SecondKey}", QuestionDifficulty.Easy, true, second.Id, revision: 2);
            updated.Tipps.Add("Updated second hint");
            yield return db.InstallAsync(new QuestionPack
            {
                Id = Guid.NewGuid(),
                Name = "Shared questions",
                Questions = new[] { updated },
            }).AsUniTask().ToCoroutine();

            yield return WaitFor(() => FindPack("Games", 1, 2) != null);
            Click(FindPack("Games", 1, 2)!);
            yield return WaitFor(() => FindRecord(secondNumber) != null);
            Click(FindRecord(secondNumber)!);

            // A solved record still plays its clip; the quiz shows the saved state and the updated hint.
            Assert.That(FindRecord(secondNumber)!.ClassListContains("correct"), Is.True);
            yield return WaitFor(() => source.clip == testClips.Second);
            Assert.That(HintTexts(quiz), Is.EqualTo(new[] { "Updated second hint" }));
        }

        /// <summary>
        ///     Verifies that unlocking the next round celebrates and that a reopened pack starts on the first round.
        /// </summary>
        /// <returns>The Unity test coroutine.</returns>
        [UnityTest]
        public IEnumerator UnlockingCelebratesAndReopeningStartsOnTheFirstRound()
        {
            var root = Path.Combine(Path.GetTempPath(), "musicmania-unity-" + Guid.NewGuid().ToString("N"));
            storageRoot = root;
            var db = new SqliteQuizStore(Path.Combine(root, "musicmania.db"));
            var questions = Enumerable.Range(0, 6)
                .Select(_ => new QuestionData("Song", string.Empty, QuestionDifficulty.Easy, true, Guid.NewGuid()))
                .ToArray();
            yield return db.InstallAsync(new QuestionPack
            {
                Id = Guid.NewGuid(),
                Name = "Games",
                Questions = questions,
            }).AsUniTask().ToCoroutine();
            using (UseTestPack(db))
            {
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive);
            }

            yield return WaitFor(() => FindPack("Games", 0, 6) != null);
            Click(FindPack("Games", 0, 6)!);
            yield return WaitFor(() => FindRecord(1) != null);
            var quiz = FindRoot<QuizScreen>()!;
            var banner = quiz.Q<Label>(className: "celebration-banner");
            for (var number = 1; number <= 3; number++)
            {
                Click(FindRecord(number)!);
                quiz.Q<TextField>("answer").value = "Song";
                Click(quiz.Q<Button>("submit"));
                Assert.That(banner.style.display.value == DisplayStyle.Flex, Is.EqualTo(number == 3), $"Banner after answer {number}");
            }

            Assert.That(banner.text, Is.EqualTo("Nächste 5 freigeschaltet!"));
            Assert.That(quiz.Q<Button>("nextRound").enabledSelf, Is.True);

            Click(quiz.Q<Button>("exit"));
            yield return WaitFor(() => FindPack("Games", 3, 6) != null);
            Click(FindPack("Games", 3, 6)!);
            yield return WaitFor(() => FindRecord(1) != null);
            Assert.That(FindRecord(6), Is.Null, "The reopened pack shows the first round.");
        }

        /// <summary>
        ///     Verifies that the arrow moves exactly one round and the latest-round button jumps to the furthest round.
        /// </summary>
        /// <returns>The Unity test coroutine.</returns>
        [UnityTest]
        public IEnumerator ArrowStepsOneRoundAndLatestRoundJumpsAhead()
        {
            var root = Path.Combine(Path.GetTempPath(), "musicmania-unity-" + Guid.NewGuid().ToString("N"));
            storageRoot = root;
            var db = new SqliteQuizStore(Path.Combine(root, "musicmania.db"));
            var questions = Enumerable.Range(0, 15)
                .Select(_ => new QuestionData("Song", string.Empty, QuestionDifficulty.Easy, true, Guid.NewGuid()))
                .ToArray();
            yield return db.InstallAsync(new QuestionPack
            {
                Id = Guid.NewGuid(),
                Name = "Games",
                Questions = questions,
            }).AsUniTask().ToCoroutine();
            using (UseTestPack(db))
            {
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive);
            }

            yield return WaitFor(() => FindPack("Games", 0, 15) != null);
            Click(FindPack("Games", 0, 15)!);
            yield return WaitFor(() => FindRecord(1) != null);
            var quiz = FindRoot<QuizScreen>()!;
            var latest = quiz.Q<Button>("nextAction");
            foreach (var first in new[] { 1, 6 })
            {
                for (var number = first; number < first + 3; number++)
                {
                    Click(FindRecord(number)!);
                    quiz.Q<TextField>("answer").value = "Song";
                    Click(quiz.Q<Button>("submit"));
                }

                Click(quiz.Q<Button>("nextRound"));
                yield return WaitFor(() => FindRecord(first + 5) != null);
            }

            // Rounds one to three are open; go back to the first and step forward once.
            Click(quiz.Q<Button>("previousRound"));
            yield return WaitFor(() => FindRecord(6) != null);
            Click(quiz.Q<Button>("previousRound"));
            yield return WaitFor(() => FindRecord(1) != null);
            Assert.That(latest.style.display.value, Is.EqualTo(DisplayStyle.Flex));

            Click(quiz.Q<Button>("nextRound"));
            yield return WaitFor(() => FindRecord(6) != null);
            Assert.That(FindRecord(11), Is.Null, "The arrow moves one round, not to the end.");

            Click(quiz.Q<Button>("previousRound"));
            yield return WaitFor(() => FindRecord(1) != null);
            Click(latest);
            yield return WaitFor(() => FindRecord(11) != null);
            Assert.That(quiz.Q<Button>("nextRound").enabledSelf, Is.False);
            Assert.That(latest.style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        /// <summary>
        ///     Verifies typed resource handles share identical keys while different addresses release independently.
        /// </summary>
        /// <returns>The Unity test coroutine.</returns>
        [UnityTest]
        public IEnumerator ReleasesTwoAddressesIndependentlyAndSharesTheSameHandle()
        {
            yield return RegisterTestClips();
            yield return UniTask.ToCoroutine(async () =>
            {
                using var resources = new ResourceManager();
                var handleA = resources.GetResource<AudioClip>($"addressables://{FirstKey}");
                var handleB = resources.GetResource<AudioClip>($"addressables://{SecondKey}");
                using var first = await handleA.AcquireAsync(CancellationToken.None);
                using var second = await handleB.AcquireAsync(CancellationToken.None);
                using var shared = await handleA.AcquireAsync(CancellationToken.None);

                Assert.That(first.Asset, Is.SameAs(shared.Asset));
                Assert.That(clips!.Provided.Count(key => key == FirstKey), Is.EqualTo(1));
                first.Dispose();
                Assert.That(clips.Released, Is.Empty);

                shared.Dispose();
                await UniTask.WaitUntil(() => clips.Released.Count > 0).Timeout(TimeSpan.FromSeconds(5));
                Assert.That(clips.Released, Is.EqualTo(new[] { FirstKey }));
                Assert.That(second.Asset, Is.SameAs(clips.Second));

                second.Dispose();
                await UniTask.WaitUntil(() => clips.Released.Count > 1).Timeout(TimeSpan.FromSeconds(5));
                Assert.That(clips.Released, Is.EqualTo(new[] { FirstKey, SecondKey }));
            });
        }

        /// <summary>
        ///     Verifies cancellation of one consumer does not cancel a shared pending load needed by another.
        /// </summary>
        /// <returns>The Unity test coroutine.</returns>
        [UnityTest]
        public IEnumerator CancellingOneWaiterKeepsTheSharedLoadAvailable()
        {
            return UniTask.ToCoroutine(async () =>
            {
                var clip = AudioClip.Create("Pending quiz clip", 100, 1, 1000, false);
                try
                {
                    var provider = new PendingClipProvider();
                    using var handle = new ResourceHandle<AudioClip>("test", provider);
                    using var cancelled = new CancellationTokenSource();
                    var first = handle.AcquireAsync(cancelled.Token);
                    var second = handle.AcquireAsync(CancellationToken.None);
                    Assert.That(provider.LoadCount, Is.EqualTo(1));
                    cancelled.Cancel();

                    try
                    {
                        using var unexpected = await first.Timeout(TimeSpan.FromSeconds(5));
                        Assert.Fail("The cancelled caller received a lease.");
                    }
                    catch (OperationCanceledException)
                    {
                    }

                    provider.Completion.TrySetResult(clip);
                    using var lease = await second.Timeout(TimeSpan.FromSeconds(5));

                    Assert.That(lease.Asset, Is.SameAs(clip));
                    Assert.That(provider.ReleaseCount, Is.Zero);
                    lease.Dispose();
                    Assert.That(provider.ReleaseCount, Is.EqualTo(1));
                }
                finally
                {
                    Object.Destroy(clip);
                }
            });
        }

        /// <summary>
        ///     Unloads scenes and test assets after each Play Mode test.
        /// </summary>
        /// <returns>The Unity test coroutine.</returns>
        [UnityTearDown]
        public IEnumerator UnloadTestScenes()
        {
            foreach (var sceneName in new[] { "CategorieScene", "AppLoad" })
            {
                var scene = SceneManager.GetSceneByName(sceneName);
                if (scene.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }

            if (storageRoot != null)
            {
                Directory.Delete(storageRoot, true);
                storageRoot = null;
            }

            if (locator != null)
            {
                Addressables.RemoveResourceLocator(locator);
            }

            if (clips != null)
            {
                Addressables.ResourceManager.ResourceProviders.Remove(clips);
                Object.Destroy(clips.First);
                Object.Destroy(clips.Second);
            }
        }

        private static IEnumerator WaitFor(Func<bool> ready)
        {
            var deadline = Time.realtimeSinceStartup + 10f;
            while (!ready() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(ready(), Is.True, "Timed out waiting for the quiz UI or clip.");
        }

        private static VisualElement? FindRoot<T>()
            where T : ScreenBase
        {
            var screen = Object.FindAnyObjectByType<T>();
            return screen == null ? null : screen.GetComponent<UIDocument>().rootVisualElement;
        }

        private static void AssertInside(VisualElement viewport, VisualElement element)
        {
            var area = viewport.worldBound;
            var bounds = element.worldBound;
            var label = $"{element.name} ({element.GetClasses().FirstOrDefault()}) at {bounds} in {area}";
            Assert.That(bounds.width, Is.GreaterThan(0f), label);
            Assert.That(bounds.height, Is.GreaterThan(0f), label);
            Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(area.xMin - 1f), label);
            Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(area.yMin - 1f), label);
            Assert.That(bounds.xMax, Is.LessThanOrEqualTo(area.xMax + 1f), label);
            Assert.That(bounds.yMax, Is.LessThanOrEqualTo(area.yMax + 1f), label);
        }

        private static Button? FindRecord(int number)
        {
            return FindRoot<QuizScreen>()?.Query<Button>(className: "question").ToList().FirstOrDefault(
                button => button.Q<Label>(className: "vinyl-number")?.text == number.ToString());
        }

        private static Button? FindPack(string name, int solved, int total)
        {
            var progress = $"{solved} / {total} gelöst";
            var card = FindRoot<MainScreen>()?.Query(className: "pack-card").ToList().FirstOrDefault(
                element => element.Q<Label>(className: "cover-title")?.text == name
                    && element.Q<Label>(className: "pack-progress")?.text == progress);
            return card?.Q<Button>(className: "pack-open");
        }

        private static string[] HintTexts(VisualElement quiz) =>
            quiz.Q("revealedHints").Query<Label>(className: "hint-text").ToList().Select(label => label.text).ToArray();

        private static void Click(Button button)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

        private static IDisposable UseTestPack(SqliteQuizStore database) =>
            LifetimeScope.Enqueue(builder =>
            {
                builder.RegisterInstance(database);
                builder.RegisterInstance<IQuizCatalog>(database);
            });

        private IEnumerator RegisterTestClips()
        {
            var initialization = Addressables.InitializeAsync(false);
            yield return initialization;
            Addressables.Release(initialization);

            clips = new ClipProvider();
            Addressables.ResourceManager.ResourceProviders.Add(clips);
            locator = new ResourceLocationMap(clips.ProviderId);
            AddClip(FirstKey);
            AddClip(SecondKey);
            Addressables.AddResourceLocator(locator);
        }

        private void AddClip(string key)
        {
            var providerId = clips!.ProviderId;
            locator!.Add(key, new ResourceLocationBase(key, $"{providerId}/{key}", providerId, typeof(AudioClip)));
        }

        /// <summary>
        ///     Provides a controllable pending audio load for the shared-waiter test.
        /// </summary>
        private sealed class PendingClipProvider : Musicmania.ResourceManagement.Providers.IResourceProvider
        {
            /// <summary>
            ///     Gets the number of provider load calls.
            /// </summary>
            public int LoadCount { get; private set; }

            /// <summary>
            ///     Gets the number of provider release calls.
            /// </summary>
            public int ReleaseCount { get; private set; }

            /// <summary>
            ///     Gets the completion source used to finish the test load.
            /// </summary>
            public UniTaskCompletionSource<AudioClip> Completion { get; } = new();

            /// <inheritdoc />
            public async UniTask<T> LoadAsync<T>(string key, CancellationToken cancellationToken)
                where T : Object
            {
                LoadCount++;
                var clip = await Completion.Task.AttachExternalCancellation(cancellationToken);
                return (T)(Object)clip;
            }

            /// <inheritdoc />
            public void Unload(Object? asset) => ReleaseCount++;

            /// <inheritdoc />
            public void Save()
            {
            }
        }

        /// <summary>
        ///     Provides synthetic Addressable audio clips and records provider calls.
        /// </summary>
        private sealed class ClipProvider : ResourceProviderBase
        {
            /// <summary>
            ///     Initializes a new instance of the <see cref="ClipProvider"/> class.
            /// </summary>
            public ClipProvider()
            {
                m_ProviderId = $"{nameof(ClipProvider)}-{Guid.NewGuid():N}";
            }

            /// <summary>
            ///     Gets the first generated test clip.
            /// </summary>
            public AudioClip First { get; } = AudioClip.Create("Quiz test first", 22050, 1, 22050, false);

            /// <summary>
            ///     Gets the second generated test clip.
            /// </summary>
            public AudioClip Second { get; } = AudioClip.Create("Quiz test second", 22050, 1, 22050, false);

            /// <summary>
            ///     Gets the keys recorded by provide calls.
            /// </summary>
            public List<string> Provided { get; } = new();

            /// <summary>
            ///     Gets the keys recorded by release calls.
            /// </summary>
            public List<string> Released { get; } = new();

            /// <inheritdoc />
            public override Type GetDefaultType(IResourceLocation location) => typeof(AudioClip);

            /// <inheritdoc />
            public override void Provide(ProvideHandle provideHandle)
            {
                var key = provideHandle.Location.PrimaryKey;
                Provided.Add(key);
                provideHandle.Complete(key == FirstKey ? First : Second, true, null);
            }

            /// <inheritdoc />
            public override void Release(IResourceLocation location, object obj) => Released.Add(location.PrimaryKey);
        }
    }
}
