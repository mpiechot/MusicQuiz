#nullable enable

using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.ResourceManagement;
using Musicmania.ResourceManagement.Providers;
using Musicmania.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Musicmania.Tests
{
    public sealed class ResourceLifetimeTests
    {
        [Test]
        public void CacheDistinguishesRequestedTypes()
        {
            var settings = ScriptableObject.CreateInstance<ResourceSettings>();
            try
            {
                using var manager = new ResourceManager(settings);
                const string key = "resources://shared";

                var sprite = manager.GetResource<Sprite>(key);
                var audio = manager.GetResource<AudioClip>(key);

                Assert.That(manager.GetResource<Sprite>(key), Is.SameAs(sprite));
                Assert.That(manager.GetResource<AudioClip>(key), Is.SameAs(audio));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [UnityTest]
        public IEnumerator DisposingAHandleReleasesAllReferencesExactlyOnce()
        {
            return UniTask.ToCoroutine(async () =>
            {
                var clip = AudioClip.Create("Test Clip", 441, 1, 44100, false);
                try
                {
                    var provider = new ClipProvider(clip);
                    var handle = new ResourceHandle<AudioClip>("test", provider);

                    await handle.LoadAsync(CancellationToken.None);
                    await handle.LoadAsync(CancellationToken.None);
                    handle.Unload();

                    Assert.That(handle.RefCount, Is.EqualTo(1));
                    Assert.That(provider.UnloadCount, Is.Zero);

                    handle.Dispose();
                    handle.Unload();
                    handle.Dispose();

                    Assert.That(handle.IsLoaded, Is.False);
                    Assert.That(handle.RefCount, Is.Zero);
                    Assert.That(provider.UnloadCount, Is.EqualTo(1));
                }
                finally
                {
                    Object.Destroy(clip);
                }
            });
        }

        private sealed class ClipProvider : IResourceProvider
        {
            private readonly AudioClip clip;

            public ClipProvider(AudioClip clip)
            {
                this.clip = clip;
            }

            public int UnloadCount { get; private set; }

            public UniTask<T> LoadAsync<T>(string key, CancellationToken cancellationToken)
                where T : Object
                => UniTask.FromResult((T)(Object)clip);

            public void Unload() => UnloadCount++;

            public void Save()
            {
            }
        }
    }
}
