#nullable enable

using Musicmania.Settings.Ui;
using Musicmania.Ui.Screens;
using Musicmania.Ui.Screens.MainMenu;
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
        private readonly QuizScreen quizScreenPrefab;
        private readonly MainScreen mainScreenPrefab;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ScreenCreator"/> class.
        /// </summary>
        /// <param name="resolver">The scene scope's resolver.</param>
        /// <param name="prefabs">The existing screen prefabs.</param>
        public ScreenCreator(IObjectResolver resolver, ScreenPrefabCollection prefabs)
        {
            this.resolver = resolver;
            quizScreenPrefab = prefabs.QuizScreenPrefab;
            mainScreenPrefab = prefabs.MainScreenPrefab;
        }

        /// <summary>
        ///     Creates and initializes the quiz screen.
        /// </summary>
        /// <returns>The quiz screen instance.</returns>
        public QuizScreen CreateQuizScreen()
        {
            var quizScreen = resolver.Instantiate(quizScreenPrefab);
            quizScreen.Initialize();
            return quizScreen;
        }

        /// <summary>
        ///     Creates and initializes the main screen.
        /// </summary>
        /// <returns>The main screen instance.</returns>
        public MainScreen CreateMainScreen()
        {
            var mainScreen = resolver.Instantiate(mainScreenPrefab);
            mainScreen.Initialize();
            return mainScreen;
        }
    }
}
