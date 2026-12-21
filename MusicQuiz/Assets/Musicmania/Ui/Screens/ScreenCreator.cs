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
    ///     Creates and injects the screen prefabs.
    /// </summary>
    public class ScreenCreator
    {
        private readonly IObjectResolver resolver;
        private readonly Transform parent;
        private readonly QuizScreen quizScreenPrefab;
        private readonly MainScreen mainScreenPrefab;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ScreenCreator"/> class.
        /// </summary>
        /// <param name="resolver">The scene scope's resolver.</param>
        /// <param name="prefabs">The existing screen prefabs.</param>
        /// <param name="parent">The scene scope that owns the screen instances.</param>
        public ScreenCreator(IObjectResolver resolver, ScreenPrefabCollection prefabs, Transform parent)
        {
            this.resolver = resolver;
            this.parent = parent;
            quizScreenPrefab = prefabs.QuizScreenPrefab;
            mainScreenPrefab = prefabs.MainScreenPrefab;
        }

        /// <summary>
        ///     Creates and initializes the quiz screen.
        /// </summary>
        /// <returns>The quiz screen instance.</returns>
        public QuizScreen CreateQuizScreen()
        {
            var quizScreen = resolver.Instantiate(quizScreenPrefab, parent);
            quizScreen.Initialize();
            return quizScreen;
        }

        /// <summary>
        ///     Creates and initializes the main screen.
        /// </summary>
        /// <returns>The main screen instance.</returns>
        public MainScreen CreateMainScreen()
        {
            var mainScreen = resolver.Instantiate(mainScreenPrefab, parent);
            mainScreen.Initialize();
            return mainScreen;
        }
    }
}
