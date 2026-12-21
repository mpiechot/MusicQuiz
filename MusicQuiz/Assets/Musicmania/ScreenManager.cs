#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Musicmania.Data.Categories;
using Musicmania.Questions;
using Musicmania.Screens;
using Musicmania.Ui.Screens;
using Musicmania.Ui.Screens.MainMenu;
using UnityEngine;

namespace Musicmania
{
    /// <summary>
    ///     Coordinates question pack navigation and displays the status of progress saves.
    /// </summary>
    public sealed class ScreenManager : IDisposable
    {
        private readonly ScreenCreator screenCreator;
        private readonly IQuizCatalog catalog;
        private readonly IQuizProgressStore progressStore;
        private readonly string profileId;
        private readonly ProgressWriteQueue saves;
        private readonly Dictionary<string, (int Version, QuizSession Session)> sessions = new(StringComparer.Ordinal);
        private readonly CancellationTokenSource lifetime = new();
        private string? activePack;
        private CancellationTokenSource? loadingCategory;
        private MainScreen? menu;
        private QuizScreen? quiz;
        private ScreenBase? current;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ScreenManager"/> class.
        /// </summary>
        /// <param name="screenCreator">The factory for the UI Toolkit screens.</param>
        /// <param name="catalog">The source of the pack summaries displayed in the menu.</param>
        /// <param name="progressStore">The store for sessions and progress snapshots.</param>
        /// <param name="profileId">The active profile used to load and save sessions.</param>
        public ScreenManager(ScreenCreator screenCreator, IQuizCatalog catalog, IQuizProgressStore progressStore, string profileId)
        {
            this.screenCreator = screenCreator;
            this.catalog = catalog;
            this.progressStore = progressStore;
            this.profileId = profileId;
            saves = new ProgressWriteQueue(progressStore, profileId);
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

        /// <summary>
        ///     Restores or reuses the active profile's pack session; a newer selection cancels the previous request.
        /// </summary>
        /// <param name="category">The selected question pack summary.</param>
        /// <returns>The category loading operation.</returns>
        private async UniTask LoadCategoryAsync(CategoryData category)
        {
            if (menu == null)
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
                    var session = await progressStore.OpenAsync(profileId, category.Id, request.Token);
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
                quiz.Bind(category, saved.Session);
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

        /// <summary>
        ///     Flushes pending snapshots without updating Unity UI, including from the bounded quit handler.
        /// </summary>
        /// <returns>The task that completes when pending progress is committed or propagates a write error.</returns>
        internal Task FlushPendingProgressAsync() => saves.FlushAsync();

        /// <summary>
        ///     Flushes pending progress and reports recoverable persistence failures in the visible UI.
        /// </summary>
        /// <returns>The asynchronous save and status operation.</returns>
        internal async UniTask FlushProgress()
        {
            try
            {
                await FlushPendingProgressAsync();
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

        /// <summary>
        ///     Queues an immutable progress snapshot against the currently active pack and starts a best-effort flush.
        /// </summary>
        /// <param name="progress">The changed question state.</param>
        private void QueueProgress(QuestionProgress progress)
        {
            if (activePack != null)
            {
                saves.Enqueue(activePack, progress);
                quiz?.SetSaveStatus("Wird gespeichert …", false);
                FlushProgress().Forget();
            }
        }

        private void RetrySave() => FlushProgress().Forget();

        private void ResetProgress() => ResetProgressAsync().Forget();

        /// <summary>
        ///     Flushes pending writes before deleting progress, then invalidates the cached session so the next open can assign new positions.
        /// </summary>
        /// <returns>The asynchronous reset operation.</returns>
        private async UniTask ResetProgressAsync()
        {
            var packId = activePack;
            if (packId == null)
            {
                return;
            }

            var screen = quiz;
            var token = lifetime.Token;
            if (screen != null)
            {
                screen.SetResetPending(true);
            }

            try
            {
                await FlushPendingProgressAsync();
                await progressStore.ResetAsync(profileId, packId, token);
                token.ThrowIfCancellationRequested();
                sessions.Remove(packId);
                ReturnToMenu();
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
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

        /// <summary>
        ///     Returns to the menu and refreshes saved progress without blocking navigation.
        /// </summary>
        private void ReturnToMenu()
        {
            CancelCategoryLoad();
            if (menu != null)
            {
                ChangeScreen(menu);
                RefreshMenuProgress(menu, lifetime.Token).Forget();
            }
        }

        /// <summary>
        ///     Updates pack totals after saving and ignores results that would overwrite a newer navigation state.
        /// </summary>
        /// <param name="screen">The menu instance to update.</param>
        /// <param name="token">The application lifetime cancellation token.</param>
        /// <returns>The asynchronous menu refresh operation.</returns>
        private async UniTask RefreshMenuProgress(MainScreen screen, CancellationToken token)
        {
            try
            {
                await FlushPendingProgressAsync();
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

        /// <summary>
        ///     Cancels an in-flight pack selection before another screen can become active.
        /// </summary>
        private void CancelCategoryLoad()
        {
            var request = loadingCategory;
            loadingCategory = null;
            request?.Cancel();
        }

        /// <summary>
        ///     Changes visibility only when the target differs from the current screen.
        /// </summary>
        /// <param name="next">The screen to show.</param>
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
