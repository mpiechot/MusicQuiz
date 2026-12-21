#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Musicmania.Data.Categories;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Settings;
using Musicmania.Ui.Screens;
using Musicmania.Ui.Screens.MainMenu;
using NUnit.Framework;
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
    public sealed class AppNavigationTests
    {
        private const string FirstKey = "test/musicmania/first";
        private const string SecondKey = "test/musicmania/second";

        private ResourceLocationMap? locator;
        private ClipProvider? clips;
        private string? storageRoot;

        [UnityTest]
        public IEnumerator AppLoadInstallsTheBundledGamesPack()
        {
            var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "musicmania-unity-" + Guid.NewGuid().ToString("N"));
            storageRoot = root;
            var db = new Musicmania.Sqlite.SqliteQuizStore(System.IO.Path.Combine(root, "musicmania.db"));
            var catalog = new InstalledQuizCatalog(db, Application.streamingAssetsPath, root, System.IO.Path.Combine(root, "saves"));
            using (LifetimeScope.Enqueue(builder => builder.RegisterInstance<IQuizCatalog>(catalog)))
            {
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive);
            }

            yield return WaitFor(() => FindButton<MainScreen>("Games · 0/47") != null);
            Assert.That(Object.FindFirstObjectByType<AudioPlayer>().GetComponent<AudioSource>().clip, Is.Null);
        }

        [UnityTest]
        public IEnumerator AppLoadRestoresSavedAnswerAndHintAfterSceneRestart()
        {
            var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "musicmania-unity-" + Guid.NewGuid().ToString("N"));
            storageRoot = root;
            var path = System.IO.Path.Combine(root, "musicmania.db");
            var db = new Musicmania.Sqlite.SqliteQuizStore(path);
            var question = new QuestionData("Song One", string.Empty, QuestionDifficulty.Easy, true, "one");
            question.Tipps.Add("A saved hint");
            var install = db.InstallAsync(new QuestionPack
            {
                Id = "games",
                Name = "Games",
                Questions = new[] { question },
            });
            yield return install.AsUniTask().ToCoroutine();
            using (LifetimeScope.Enqueue(builder => builder.RegisterInstance<IQuizCatalog>(db)))
            {
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive);
            }

            yield return WaitFor(() => FindButton<MainScreen>("Games · 0/1") != null);
            Assert.That(SceneManager.GetSceneByName("CategorieScene").isLoaded, Is.True);
            Click(FindButton<MainScreen>("Games · 0/1")!);
            yield return WaitFor(() => FindButton<QuizScreen>("Frage 1") != null);
            Click(FindButton<QuizScreen>("Frage 1")!);
            var quiz = FindRoot<QuizScreen>()!;
            quiz.Q<TextField>("answer").value = "Song One";
            Click(quiz.Q<Button>("submit"));
            Click(quiz.Q<Button>("hint"));
            Click(quiz.Q<Button>("exit"));
            yield return WaitFor(() => FindButton<MainScreen>("Games · 1/1") != null);

            yield return SceneManager.UnloadSceneAsync("CategorieScene");
            yield return SceneManager.UnloadSceneAsync("AppLoad");
            using (LifetimeScope.Enqueue(builder => builder.RegisterInstance<IQuizCatalog>(new Musicmania.Sqlite.SqliteQuizStore(path))))
            {
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive);
            }

            yield return WaitFor(() => FindButton<MainScreen>("Games · 1/1") != null);
            Click(FindButton<MainScreen>("Games · 1/1")!);
            yield return WaitFor(() => FindButton<QuizScreen>("Frage 1") != null);
            Click(FindButton<QuizScreen>("Frage 1")!);
            quiz = FindRoot<QuizScreen>()!;
            Assert.That(quiz.Q<TextField>("answer").value, Is.EqualTo("Song One"));
            Assert.That(quiz.Q<Label>("answerResult").text, Is.EqualTo("Richtig"));
            Assert.That(quiz.Q<Label>("currentHint").text, Is.EqualTo("A saved hint"));
        }

        [UnityTest]
        public IEnumerator OpensAQuizPlaysTwoClipsAndKeepsTheSameNumberingOnReturn()
        {
            yield return RegisterTestClips();

            var catalog = new TestCatalog();
            using (LifetimeScope.Enqueue(builder => builder.RegisterInstance<IQuizCatalog>(catalog)))
            {
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive);
            }

            yield return WaitFor(() => FindButton<MainScreen>("Games") != null);
            var menu = FindRoot<MainScreen>()!;
            Assert.That(menu.Q<Image>(className: "category-image").sprite, Is.Not.Null);

            Click(FindButton<MainScreen>("Games")!);
            yield return WaitFor(() => FindButton<QuizScreen>("Frage 1") != null);
            var quiz = FindRoot<QuizScreen>()!;
            Assert.That(menu.style.display.value, Is.EqualTo(DisplayStyle.None));
            var source = Object.FindFirstObjectByType<AudioPlayer>().GetComponent<AudioSource>();

            Click(FindButton<QuizScreen>("Frage 1")!);
            yield return WaitFor(() => source.clip == clips.First);
            Click(FindButton<QuizScreen>("Frage 2")!);
            yield return WaitFor(() => source.clip == clips.Second);
            Assert.That(clips.Released, Does.Contain(FirstKey));

            quiz.Q<TextField>("answer").value = "Song Two";
            Click(quiz.Q<Button>("submit"));
            Assert.That(quiz.Q<Label>("answerResult").text, Is.EqualTo("Richtig"));
            Click(quiz.Q<Button>("hint"));
            Assert.That(quiz.Q<Label>("currentHint").text, Is.EqualTo("Second hint"));

            Click(quiz.Q<Button>("exit"));
            Assert.That(menu.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(source.clip, Is.Null);
            Assert.That(clips.Released, Does.Contain(SecondKey));

            Click(FindButton<MainScreen>("Games")!);
            yield return WaitFor(() => FindButton<QuizScreen>("Frage 2") != null);
            Click(FindButton<QuizScreen>("Frage 2")!);
            yield return WaitFor(() => source.clip == clips.Second);

            Assert.That(quiz.Q<Label>("answerResult").text, Is.EqualTo("Richtig"));
            Assert.That(catalog.QuestionLoads, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator LoadsAnImportedClipThroughSharedLeasesAfterRemovingTheSource()
        {
            var executable = Environment.GetEnvironmentVariable("MUSICMANIA_FFMPEG");
            if (string.IsNullOrWhiteSpace(executable))
            {
                Assert.Ignore("Set MUSICMANIA_FFMPEG to run the local MP3 playback test.");
            }

            return UniTask.ToCoroutine(async () =>
            {
                var files = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "musicmania-unity-" + Guid.NewGuid().ToString("N"));
                storageRoot = files;
                System.IO.Directory.CreateDirectory(files);
                var source = System.IO.Path.Combine(files, "tone.wav");
                var db = new Musicmania.Sqlite.SqliteQuizStore(System.IO.Path.Combine(files, "musicmania.db"));
                await Task.Run(() =>
                {
                    var configuration = new System.Diagnostics.ProcessStartInfo(executable!)
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    };
                    foreach (var argument in new[] { "-v", "error", "-f", "lavfi", "-i", "sine=frequency=440:duration=1", source })
                    {
                        configuration.ArgumentList.Add(argument);
                    }

                    using var generator = System.Diagnostics.Process.Start(configuration)!;
                    generator.WaitForExit();
                    Assert.That(generator.ExitCode, Is.Zero);
                });

                var key = await db.ImportClipAsync(source, TimeSpan.FromSeconds(.25), TimeSpan.FromSeconds(.5),
                    executable!, string.Empty, string.Empty, false, CancellationToken.None);
                System.IO.File.Delete(source);

                var settings = ScriptableObject.CreateInstance<ResourceSettings>();
                try
                {
                    using var manager = new ResourceManager(settings, db);
                    var handle = manager.GetResource<AudioClip>(key);
                    var elapsed = System.Diagnostics.Stopwatch.StartNew();
                    using var first = await handle.AcquireAsync(CancellationToken.None);
                    TestContext.Out.WriteLine($"First local clip acquire: {elapsed.Elapsed.TotalMilliseconds:F1} ms.");
                    using var second = await handle.AcquireAsync(CancellationToken.None);
                    Assert.That(first.Asset.length, Is.InRange(.4f, .65f));
                    Assert.That(second.Asset, Is.SameAs(first.Asset));
                    first.Dispose();
                    var player = new GameObject("Local clip smoke test", typeof(AudioSource));
                    try
                    {
                        var audio = player.GetComponent<AudioSource>();
                        audio.clip = second.Asset;
                        audio.Play();
                        Assert.That(audio.isPlaying, Is.True);
                        audio.Stop();
                    }
                    finally
                    {
                        Object.Destroy(player);
                    }
                }
                finally
                {
                    Object.Destroy(settings);
                }
            });
        }

        [UnityTest]
        public IEnumerator ReleasesTwoAddressesIndependentlyAndSharesTheSameHandle()
        {
            yield return RegisterTestClips();
            yield return UniTask.ToCoroutine(async () =>
            {
                var settings = ScriptableObject.CreateInstance<ResourceSettings>();
                try
                {
                    using var resources = new ResourceManager(settings);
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
                }
                finally
                {
                    Object.Destroy(settings);
                }
            });
        }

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
                System.IO.Directory.Delete(storageRoot, true);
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
            var screen = Object.FindFirstObjectByType<T>();
            return screen == null ? null : screen.GetComponent<UIDocument>().rootVisualElement;
        }

        private static Button? FindButton<T>(string text)
            where T : ScreenBase
        {
            return FindRoot<T>()?.Query<Button>().ToList().FirstOrDefault(button => button.text == text);
        }

        private static void Click(Button button)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

        private sealed class TestCatalog : IQuizCatalog
        {
            public int QuestionLoads { get; private set; }

            public Task<IReadOnlyList<CategoryData>> LoadCategoriesAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult<IReadOnlyList<CategoryData>>(new[]
                {
                    new CategoryData { Id = "games", Name = "Games" },
                });
            }

            public Task<IReadOnlyList<QuestionData>> LoadQuestionsAsync(string categoryId, CancellationToken cancellationToken)
            {
                QuestionLoads++;
                var first = new QuestionData("Song One", $"addressables://{FirstKey}", QuestionDifficulty.Easy, true);
                var second = new QuestionData("Song Two", $"addressables://{SecondKey}", QuestionDifficulty.Medium, true);
                second.Tipps.Add("Second hint");
                return Task.FromResult<IReadOnlyList<QuestionData>>(new[] { first, second });
            }
        }

        private sealed class PendingClipProvider : Musicmania.ResourceManagement.Providers.IResourceProvider
        {
            public int LoadCount { get; private set; }

            public int ReleaseCount { get; private set; }

            public UniTaskCompletionSource<AudioClip> Completion { get; } = new();

            public async UniTask<T> LoadAsync<T>(string key, CancellationToken cancellationToken)
                where T : Object
            {
                LoadCount++;
                var clip = await Completion.Task.AttachExternalCancellation(cancellationToken);
                return (T)(Object)clip;
            }

            public void Unload(Object? asset) => ReleaseCount++;

            public void Save()
            {
            }
        }

        private sealed class ClipProvider : ResourceProviderBase
        {
            public ClipProvider()
            {
                m_ProviderId = $"{nameof(ClipProvider)}-{Guid.NewGuid():N}";
            }

            public AudioClip First { get; } = AudioClip.Create("Quiz test first", 22050, 1, 22050, false);

            public AudioClip Second { get; } = AudioClip.Create("Quiz test second", 22050, 1, 22050, false);

            public List<string> Provided { get; } = new();

            public List<string> Released { get; } = new();

            public override Type GetDefaultType(IResourceLocation location) => typeof(AudioClip);

            public override void Provide(ProvideHandle handle)
            {
                var key = handle.Location.PrimaryKey;
                Provided.Add(key);
                handle.Complete(key == FirstKey ? First : Second, true, null);
            }

            public override void Release(IResourceLocation location, object obj) => Released.Add(location.PrimaryKey);
        }
    }
}
