#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Musicmania.Data.Categories;
using Musicmania.Questions;
using Musicmania.Screens;
using Musicmania.Sqlite;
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
        private readonly ProgressWriteQueue? saves;
        private readonly IQuizProgressStore? progressStore;
        private string? activePack;
        private readonly Dictionary<string, (int Version, QuizSession Session)> sessions = new(StringComparer.Ordinal);
        private readonly System.Random random = new();
        private CancellationTokenSource? loadingCategory;
        private MainScreen? menu;
        private QuizScreen? quiz;
        private ScreenBase? current;
        private readonly CancellationTokenSource lifetime = new();

        /// <summary>Initializes a new instance of the <see cref="ScreenManager"/> class.</summary>
        /// <param name="screenCreator">The factory for the UI Toolkit screens.</param>
        /// <param name="catalogs">The catalog supplied by the app configuration, if available.</param>
        public ScreenManager(ScreenCreator screenCreator, IEnumerable<IQuizCatalog> catalogs)
        {
            this.screenCreator = screenCreator;
            catalog = catalogs.LastOrDefault();
            progressStore = catalog as IQuizProgressStore;
            if (progressStore != null)
            {
                saves = new ProgressWriteQueue(progressStore, SqliteQuizStore.LocalProfile);
            }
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

            screen.SetStatus("Fragen-Pakete werden geladen …");
            try
            {
                var categories = await catalog.LoadCategoriesAsync(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                screen.ShowCategories(categories);
                screen.SetStatus(categories.Count == 0 ? "Keine Fragen-Pakete verfügbar." : string.Empty);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                screen.SetStatus("Die Fragen-Pakete konnten nicht geladen werden.");
                Debug.LogWarning(exception.Message);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            lifetime.Cancel();
            lifetime.Dispose();
            CancelCategoryLoad();
            if (menu != null)
            {
                menu.CategorySelected -= OpenCategory;
            }

            if (quiz != null)
            {
                quiz.ExitRequested -= ReturnToMenu;
                quiz.ProgressChanged -= QueueProgress;
                quiz.RetrySaveRequested -= RetrySave;
                quiz.ResetRequested -= ResetProgress;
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

                if (!sessions.TryGetValue(category.Id, out var saved) || saved.Version != category.Version)
                {
                    mainScreen.SetStatus("Fragen werden geladen …");
                    var session = progressStore == null
                        ? new QuizSession(await catalog.LoadQuestionsAsync(category.Id, request.Token), random)
                        : await progressStore.OpenAsync(SqliteQuizStore.LocalProfile, category.Id, request.Token);
                    request.Token.ThrowIfCancellationRequested();
                    if (session.Questions.Count == 0)
                    {
                        mainScreen.SetStatus("Dieses Fragen-Paket enthält keine Fragen.");
                        return;
                    }

                    saved = (category.Version, session);
                    sessions[category.Id] = saved;
                }

                if (quiz == null)
                {
                    quiz = screenCreator.CreateQuizScreen();
                    quiz.ExitRequested += ReturnToMenu;
                    quiz.ProgressChanged += QueueProgress;
                    quiz.RetrySaveRequested += RetrySave;
                    quiz.ResetRequested += ResetProgress;
                }

                activePack = category.Id;
                quiz.Bind(category, saved.Session, saves != null);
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

        internal Task PendingProgress => saves?.FlushAsync() ?? Task.CompletedTask;

        internal async UniTask FlushProgress()
        {
            try
            {
                await PendingProgress;
                if (quiz != null)
                {
                    quiz.SetSaveStatus(string.Empty, false);
                }
            }
            catch (Exception exception)
            {
                if (quiz != null)
                {
                    quiz.SetSaveStatus("Der Fortschritt konnte nicht gespeichert werden.", true);
                }

                if (menu != null && current == menu)
                {
                    menu.SetStatus("Fortschritt konnte nicht gespeichert werden. Öffne das Quiz erneut, um es zu versuchen.");
                }
                Debug.LogWarning(exception.Message);
            }
        }

        private void QueueProgress(QuestionProgress progress)
        {
            if (activePack != null && saves != null)
            {
                saves.Enqueue(activePack, progress);
                quiz?.SetSaveStatus("Wird gespeichert …", false);
                FlushProgress().Forget();
            }
        }

        private void RetrySave() => FlushProgress().Forget();

        private void ResetProgress() => ResetProgressAsync().Forget();

        private async UniTask ResetProgressAsync()
        {
            var packId = activePack;
            if (packId == null || progressStore == null)
            {
                return;
            }

            var screen = quiz;
            if (screen != null)
            {
                screen.SetResetPending(true);
            }

            try
            {
                await PendingProgress;
                await progressStore.ResetAsync(SqliteQuizStore.LocalProfile, packId, CancellationToken.None);
                sessions.Remove(packId);
                ReturnToMenu();
            }
            catch (Exception exception)
            {
                if (screen != null)
                {
                    screen.SetSaveStatus("Der Fortschritt konnte nicht zurückgesetzt werden.", false);
                }

                Debug.LogWarning(exception.Message);
            }
            finally
            {
                if (screen != null)
                {
                    screen.SetResetPending(false);
                }
            }
        }

        private void ReturnToMenu()
        {
            CancelCategoryLoad();
            if (menu != null)
            {
                ChangeScreen(menu);
                RefreshMenuProgress(menu, lifetime.Token).Forget();
            }
        }

        private async UniTask RefreshMenuProgress(MainScreen screen, CancellationToken token)
        {
            if (progressStore == null || catalog == null)
            {
                return;
            }

            try
            {
                await PendingProgress;
                var categories = await catalog.LoadCategoriesAsync(token);
                if (!token.IsCancellationRequested && screen != null && current == screen && loadingCategory == null)
                {
                    screen.ShowCategories(categories);
                    screen.SetStatus(string.Empty);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                if (!token.IsCancellationRequested && screen != null && current == screen)
                {
                    screen.SetStatus("Der Fortschritt konnte nicht geladen oder gespeichert werden.");
                }

                Debug.LogWarning(exception.Message);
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
