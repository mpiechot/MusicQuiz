#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;
using VContainer.Unity;

namespace Musicmania
{
    /// <summary>Loads the presentation scene and opens the main menu.</summary>
    internal sealed class AppStart : IAsyncStartable
    {
        private const string PresentationScene = "CategorieScene";
        private readonly ScreenManager screens;

        public AppStart(ScreenManager screens)
        {
            this.screens = screens;
        }

        public async UniTask StartAsync(CancellationToken cancellation = default)
        {
            var scene = SceneManager.GetSceneByName(PresentationScene);
            if (!scene.isLoaded)
            {
                var load = SceneManager.LoadSceneAsync(PresentationScene, LoadSceneMode.Additive)
                    ?? throw new InvalidOperationException($"Scene '{PresentationScene}' could not be loaded.");
                await load.WithCancellation(cancellation);
                scene = SceneManager.GetSceneByName(PresentationScene);
            }

            SceneManager.SetActiveScene(scene);
            await screens.StartAsync(cancellation);
        }
    }
}
