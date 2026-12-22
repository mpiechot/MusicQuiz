#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Musicmania.Questions;
using Musicmania.Screens;
using Musicmania.Ui.Localization;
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
        private readonly IUiText uiText;
        private readonly ProgressWriteQueue saves;
        private readonly Dictionary<Guid, QuizSession> sessions = new();
        private readonly CancellationTokenSource lifetime = new();
        private Guid? activePackId;
        private CancellationTokenSource? loadingPack;
        private MainScreen? menu;
        private QuizScreen? quiz;
        private ScreenBase? current;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ScreenManager"/> class.
        /// </summary>
        /// <param name="screenCreator">The factory for the UI Toolkit screens.</param>
        /// <param name="catalog">The source of the pack summaries displayed in the menu.</param>
        /// <param name="progressStore">The store for sessions and progress snapshots.</param>
        /// <param name="uiText">The source of the localized status messages.</param>
        public ScreenManager(ScreenCreator screenCreator, IQuizCatalog catalog, IQuizProgressStore progressStore, IUiText uiText)
        {
            this.uiText = uiText;
            this.screenCreator = screenCreator;
            this.catalog = catalog;
            this.progressStore = progressStore;
            saves = new ProgressWriteQueue(progressStore);
        }

        /// <summary>
        ///     Shows the menu and loads pack summaries.
        /// </summary>
        /// <param name="cancellationToken">The app start token.</param>
        /// <returns>The menu loading operation.</returns>
        public async UniTask StartAsync(CancellationToken cancellationToken)
        {
            var screen = screenCreator.CreateMainScreen();
            menu = screen;
            menu.PackSelected += OpenPack;
            menu.RemovePacksRequested += RemovePacks;
            menu.RestorePacksRequested += RestorePacks;
            ChangeScreen(screen);
            screen.SetStatus(uiText.Get(UiTextKeys.MenuLoading));
            try
            {
                var packs = await catalog.LoadPacksAsync(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                screen.ShowPacks(packs);
                screen.SetStatus(packs.Count == 0 ? uiText.Get(UiTextKeys.MenuEmpty) : string.Empty);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                screen.SetStatus(uiText.Get(UiTextKeys.MenuLoadFailed));
                Debug.LogWarning(exception.Message);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            lifetime.Cancel();
            lifetime.Dispose();
            CancelPackLoad();
            if (menu != null)
            {
                menu.PackSelected -= OpenPack;
                menu.RemovePacksRequested -= RemovePacks;
                menu.RestorePacksRequested -= RestorePacks;
            }

            if (quiz != null)
            {
                quiz.ExitRequested -= ReturnToMenu;
                quiz.ProgressChanged -= QueueProgress;
                quiz.RetrySaveRequested -= RetrySave;
                quiz.ResetRequested -= ResetProgress;
            }
        }

        /// <summary>
        ///     Flushes pending snapshots without updating Unity UI, including from the bounded quit handler.
        /// </summary>
        /// <returns>The task that completes when pending progress is committed or propagates a write error.</returns>
        public Task FlushPendingProgressAsync() => saves.FlushAsync();

        /// <summary>
        ///     Flushes pending progress and reports recoverable persistence failures in the visible UI.
        /// </summary>
        /// <returns>The asynchronous save and status operation.</returns>
        public async UniTask FlushProgress()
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
                    quiz.SetSaveStatus(uiText.Get(UiTextKeys.ProgressSaveFailed), true);
                }

                if (menu != null && current == menu)
                {
                    menu.SetStatus(uiText.Get(UiTextKeys.ProgressRetryAfterReopen));
                }

                Debug.LogWarning(exception.Message);
            }
        }

        private void OpenPack(QuestionPackSummary pack) => LoadPackAsync(pack).Forget();

        /// <summary>
        ///     Reloads the pack and falls back to the last session if its pending progress could not be saved.
        /// </summary>
        /// <param name="pack">The selected question pack summary.</param>
        /// <returns>The pack loading operation.</returns>
        private async UniTask LoadPackAsync(QuestionPackSummary pack)
        {
            if (menu == null)
            {
                return;
            }

            var mainScreen = menu;
            CancelPackLoad();
            using var request = new CancellationTokenSource();
            loadingPack = request;
            try
            {
                if (pack.Id == Guid.Empty)
                {
                    throw new InvalidOperationException("The selected pack has no stable identifier.");
                }

                mainScreen.SetStatus(uiText.Get(UiTextKeys.QuizLoading));
                try
                {
                    await FlushPendingProgressAsync();
                    request.Token.ThrowIfCancellationRequested();
                    sessions.Clear();
                }
                catch (Exception exception) when (!request.IsCancellationRequested)
                {
                    Debug.LogWarning(exception.Message);
                }

                request.Token.ThrowIfCancellationRequested();
                var hasUnsavedProgress = saves.HasPending(pack.Id);
                var session = hasUnsavedProgress
                    ? sessions[pack.Id]
                    : await progressStore.OpenAsync(pack.Id, request.Token);
                request.Token.ThrowIfCancellationRequested();
                if (session.Questions.Count == 0)
                {
                    mainScreen.SetStatus(uiText.Get(UiTextKeys.QuizEmpty));
                    return;
                }

                sessions[pack.Id] = session;

                if (quiz == null)
                {
                    quiz = screenCreator.CreateQuizScreen();
                    quiz.ExitRequested += ReturnToMenu;
                    quiz.ProgressChanged += QueueProgress;
                    quiz.RetrySaveRequested += RetrySave;
                    quiz.ResetRequested += ResetProgress;
                }

                activePackId = pack.Id;
                quiz.Bind(pack, session);
                if (hasUnsavedProgress)
                {
                    quiz.SetSaveStatus(uiText.Get(UiTextKeys.ProgressSaveFailed), true);
                }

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
                    mainScreen.SetStatus(uiText.Get(UiTextKeys.QuizLoadFailed));
                    Debug.LogWarning(exception.Message);
                }
            }
            finally
            {
                if (loadingPack == request)
                {
                    loadingPack = null;
                }
            }
        }

        /// <summary>
        ///     Queues an immutable progress snapshot against the currently active pack and starts a best-effort flush.
        /// </summary>
        /// <param name="progress">The changed question state.</param>
        private void QueueProgress(QuestionProgress progress)
        {
            if (activePackId is Guid packId)
            {
                saves.Enqueue(packId, progress);
                quiz?.SetSaveStatus(uiText.Get(UiTextKeys.ProgressSaving), false);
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
            if (activePackId is not Guid packId)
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
                await progressStore.ResetAsync(packId, token);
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
                    screen.SetSaveStatus(uiText.Get(UiTextKeys.ProgressResetFailed), false);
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
        private void RemovePacks(IReadOnlyList<Guid> packIds) => RemovePacksAsync(packIds).Forget();

        private void RestorePacks() => RestorePacksAsync().Forget();

        /// <summary>
        ///     Removes packs after saving pending progress, forgets their open sessions and reloads the menu.
        /// </summary>
        /// <param name="packIds">The packs the player confirmed to remove.</param>
        /// <returns>The removal operation.</returns>
        private async UniTask RemovePacksAsync(IReadOnlyList<Guid> packIds)
        {
            try
            {
                await FlushPendingProgressAsync();
                await catalog.RemovePacksAsync(packIds, lifetime.Token);
                foreach (var packId in packIds)
                {
                    sessions.Remove(packId);
                }

                if (menu != null)
                {
                    await RefreshMenuProgress(menu, lifetime.Token);
                }
            }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                menu?.SetStatus(uiText.Get(UiTextKeys.MenuRemoveFailed));
                Debug.LogWarning(exception.Message);
            }
        }

        /// <summary>
        ///     Brings back removed packs and reloads the menu with a short status.
        /// </summary>
        /// <returns>The restore operation.</returns>
        private async UniTask RestorePacksAsync()
        {
            try
            {
                var restored = await catalog.RestoreRemovedPacksAsync(lifetime.Token);
                if (menu != null)
                {
                    await RefreshMenuProgress(menu, lifetime.Token);
                    menu.SetStatus(restored > 0 ? uiText.Get(UiTextKeys.MenuRestored, restored) : uiText.Get(UiTextKeys.MenuNothingToRestore));
                }
            }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                menu?.SetStatus(uiText.Get(UiTextKeys.MenuLoadFailed));
                Debug.LogWarning(exception.Message);
            }
        }

        private void ReturnToMenu()
        {
            CancelPackLoad();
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
                var packs = await catalog.LoadPacksAsync(token);
                if (!token.IsCancellationRequested && screen != null && current == screen && loadingPack == null)
                {
                    screen.ShowPacks(packs);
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
                    screen.SetStatus(uiText.Get(UiTextKeys.ProgressUnavailable));
                }

                Debug.LogWarning(exception.Message);
            }
        }

        /// <summary>
        ///     Cancels an in-flight pack selection before another screen can become active.
        /// </summary>
        private void CancelPackLoad()
        {
            var request = loadingPack;
            loadingPack = null;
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
