#nullable enable

using Musicmania.Data.Categories;
using Musicmania.Screens;
using Musicmania.Ui.Screens;
using Musicmania.Ui.Screens.MainMenu;
using VContainer.Unity;

namespace Musicmania
{
    /// <summary>
    /// Owns the screen transition and starts the application at the main menu.
    /// </summary>
    public sealed class ScreenManager : IStartable
    {
        private readonly ScreenCreator screenCreator;
        private MainScreen? mainScreen;
        private QuizScreen? quizScreen;
        private ScreenBase? currentScreen;

        public ScreenManager(ScreenCreator screenCreator)
        {
            this.screenCreator = screenCreator;
        }

        public void Start() => ShowMainScreen();

        public void ShowQuizScreen(CategoryData category)
        {
            if (quizScreen == null)
            {
                quizScreen = screenCreator.CreateQuizScreen();
                quizScreen.ExitRequested += ShowMainScreen;
            }

            currentScreen?.Hide();
            currentScreen = quizScreen;
            quizScreen.Show(category);
        }

        public void ShowMainScreen()
        {
            if (mainScreen == null)
            {
                mainScreen = screenCreator.CreateMainScreen();
                mainScreen.CategorySelected += ShowQuizScreen;
            }

            if (currentScreen == mainScreen)
            {
                return;
            }

            currentScreen?.Hide();
            currentScreen = mainScreen;
            mainScreen.Show();
        }
    }
}
