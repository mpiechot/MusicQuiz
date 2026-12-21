#nullable enable

using Musicmania.Settings.Ui;
using Musicmania.Ui.Screens;
using Musicmania.Ui.Screens.MainMenu;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Musicmania.Screens
{
    /// <summary>
    /// Creates injected screens under the GameObject that owns their lifetime.
    /// </summary>
    public sealed class ScreenCreator
    {
        private readonly IObjectResolver resolver;
        private readonly ScreenPrefabCollection prefabs;
        private readonly Transform parent;

        public ScreenCreator(IObjectResolver resolver, ScreenPrefabCollection prefabs, Transform parent)
        {
            this.resolver = resolver;
            this.prefabs = prefabs;
            this.parent = parent;
        }

        public MainScreen CreateMainScreen() => resolver.Instantiate(prefabs.MainScreenPrefab, parent);

        public QuizScreen CreateQuizScreen() => resolver.Instantiate(prefabs.QuizScreenPrefab, parent);
    }
}
