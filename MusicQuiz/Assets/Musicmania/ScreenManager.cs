#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.Data.Categories;
using Musicmania.Questions;
using Musicmania.Screens;
using Musicmania.Ui.Screens;
using Musicmania.Ui.Screens.MainMenu;
using UnityEngine;

namespace Musicmania
{
    /// <summary>Coordinates category loading and the app's active screen.</summary>
    public sealed class ScreenManager : IDisposable
    {
        private readonly ScreenCreator screenCreator;
        private readonly IQuizCatalog? catalog;
        private readonly Dictionary<string, QuizSession> sessions = new(StringComparer.Ordinal);
        private readonly System.Random random = new();
        private CancellationTokenSource? loadingCategory;
        private MainScreen? menu;
        private QuizScreen? quiz;
        private ScreenBase? current;

        /// <summary>Initializes a new instance of the <see cref="ScreenManager"/> class.</summary>
        /// <param name="screenCreator">The factory for the UI Toolkit screens.</param>
        /// <param name="catalogs">The catalog supplied by the app configuration, if available.</param>
        public ScreenManager(ScreenCreator screenCreator, IEnumerable<IQuizCatalog> catalogs)
        {
            this.screenCreator = screenCreator;
            catalog = catalogs.SingleOrDefault();
        }

        /// <summary>Shows the menu and loads category summaries.</summary>
        /// <param name="cancellationToken">The app start token.</param>
        /// <returns>The menu loading operation.</returns>
        public async UniTask StartAsync(CancellationToken cancellationToken)
        {
            var screen = screenCreator.CreateMainScreen();
            menu = screen;
            menu.CategorySelected += OpenCategory;
            ChangeScreen(screen);
            if (catalog == null)
            {
                screen.SetStatus("Kein Fragenkatalog konfiguriert.");
                return;
            }

            screen.SetStatus("Kategorien werden geladen …");
            try
            {
                var categories = await catalog.LoadCategoriesAsync(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                screen.ShowCategories(categories);
                screen.SetStatus(categories.Count == 0 ? "Keine Kategorien verfügbar." : string.Empty);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                screen.SetStatus("Die Kategorien konnten nicht geladen werden.");
                Debug.LogWarning(exception.Message);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            CancelCategoryLoad();
            if (menu != null)
            {
                menu.CategorySelected -= OpenCategory;
            }

            if (quiz != null)
            {
                quiz.ExitRequested -= ReturnToMenu;
            }
        }

        private void OpenCategory(CategoryData category) => LoadCategoryAsync(category).Forget();

        private async UniTask LoadCategoryAsync(CategoryData category)
        {
            if (catalog == null || menu == null)
            {
                return;
            }

            var mainScreen = menu;
            CancelCategoryLoad();
            using var request = new CancellationTokenSource();
            loadingCategory = request;
            try
            {
                if (string.IsNullOrWhiteSpace(category.Id))
                {
                    throw new InvalidOperationException("The selected category has no stable identifier.");
                }

                if (!sessions.TryGetValue(category.Id, out var session))
                {
                    mainScreen.SetStatus("Fragen werden geladen …");
                    var questions = await catalog.LoadQuestionsAsync(category.Id, request.Token);
                    request.Token.ThrowIfCancellationRequested();
                    if (questions.Count == 0)
                    {
                        mainScreen.SetStatus("Diese Kategorie enthält keine Fragen.");
                        return;
                    }

                    session = new QuizSession(questions, random);
                    sessions.Add(category.Id, session);
                }

                if (quiz == null)
                {
                    quiz = screenCreator.CreateQuizScreen();
                    quiz.ExitRequested += ReturnToMenu;
                }

                quiz.Bind(category, session);
                ChangeScreen(quiz);
                mainScreen.SetStatus(string.Empty);
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                if (!request.IsCancellationRequested && mainScreen != null)
                {
                    mainScreen.SetStatus("Die Fragen konnten nicht geladen werden.");
                    Debug.LogWarning(exception.Message);
                }
            }
            finally
            {
                if (loadingCategory == request)
                {
                    loadingCategory = null;
                }
            }
        }

        private void ReturnToMenu()
        {
            CancelCategoryLoad();
            if (menu != null)
            {
                ChangeScreen(menu);
            }
        }

        private void CancelCategoryLoad()
        {
            var request = loadingCategory;
            loadingCategory = null;
            request?.Cancel();
        }

        private void ChangeScreen(ScreenBase next)
        {
            if (current == next)
            {
                return;
            }

            current?.Hide();
            current = next;
            next.Show();
        }
    }
}
