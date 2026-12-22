#nullable enable

using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.Exceptions;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Localization;
using Musicmania.Ui.Presenter;
using Musicmania.Ui.Theming;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace Musicmania.Ui.Screens
{
    /// <summary>
    ///     Displays the active quiz session and forwards player actions.
    /// </summary>
    public sealed class QuizScreen : ScreenBase
    {
        private ResourceManager? resources;
        private IThemeProvider? theme;
        private IUiText? uiText;
        private AudioPlayer? player;
        private QuestionListPresenter? questionList;
        private ResourceImage? artwork;
        private QuizQuestion? selected;
        private TextField answer = null!;
        private Button submit = null!;
        private Button repeat = null!;
        private Button hint = null!;
        private Button exit = null!;
        private Button retrySave = null!;
        private Button resetProgress = null!;
        private CancellationTokenSource? prefetch;
        private ResourceLease<AudioClip>? prefetched;
        private string? prefetchedKey;
        private int audioRequest;
        private bool resetConfirmationPending;
        private bool initialized;

        /// <summary>
        ///     Raised when the player returns to the main menu.
        /// </summary>
        public event Action? ExitRequested;

        /// <summary>
        ///     Raised after a valid answer or hint changes the progress snapshot.
        /// </summary>
        public event Action<QuestionProgress>? ProgressChanged;

        /// <summary>
        ///     Raised when the player requests another save attempt.
        /// </summary>
        public event Action? RetrySaveRequested;

        /// <summary>
        ///     Raised only after the player confirms resetting the pack progress.
        /// </summary>
        public event Action? ResetRequested;

        private IUiText UiText => NotInitializedException.ThrowIfNull(uiText);

        /// <inheritdoc />
        public override void Hide()
        {
            InvalidatePlayback();
            ReleaseQuestions();
            artwork?.Dispose();
            selected = null;
            base.Hide();
        }

        /// <summary>
        ///     Binds the required UI controls and subscribes once to their interaction events.
        /// </summary>
        public void Initialize()
        {
            answer = Root.Q<TextField>("answer");
            submit = Root.Q<Button>("submit");
            repeat = Root.Q<Button>("repeat");
            hint = Root.Q<Button>("hint");
            exit = Root.Q<Button>("exit");
            retrySave = Root.Q<Button>("retrySave");
            resetProgress = Root.Q<Button>("resetProgress");

            answer.label = UiText.Get(UiTextKeys.QuizAnswer);
            submit.text = UiText.Get(UiTextKeys.QuizSubmit);
            repeat.text = UiText.Get(UiTextKeys.QuizRepeat);
            hint.text = UiText.Get(UiTextKeys.QuizHint);
            exit.text = UiText.Get(UiTextKeys.QuizExit);
            retrySave.text = UiText.Get(UiTextKeys.ProgressRetrySave);
            resetProgress.text = UiText.Get(UiTextKeys.ProgressReset);

            submit.clicked += Submit;
            repeat.clicked += Repeat;
            hint.clicked += RevealHint;
            exit.clicked += Exit;
            retrySave.clicked += RetrySave;
            resetProgress.clicked += ConfirmReset;
            answer.RegisterCallback<KeyDownEvent>(SubmitOnEnter, TrickleDown.TrickleDown);

            var provider = NotInitializedException.ThrowIfNull(theme);
            artwork = new ResourceImage(NotInitializedException.ThrowIfNull(resources), provider.CurrentTheme.FallbackImage);
            artwork.AddToClassList("question-artwork");
            Root.Q("artwork").Add(artwork);
            initialized = true;
        }

        /// <summary>
        ///     Binds a restored session and rebuilds the virtualized question list without opening a new progress session.
        /// </summary>
        /// <param name="pack">The selected pack summary.</param>
        /// <param name="session">The existing or restored quiz session.</param>
        public void Bind(QuestionPackSummary pack, QuizSession session)
        {
            ReleaseQuestions();
            selected = null;
            answer.SetValueWithoutNotify(string.Empty);
            Root.Q<Label>("packTitle").text = pack.Name;
            Root.Q<Label>("playbackStatus").text = string.Empty;

            questionList = new QuestionListPresenter(NotInitializedException.ThrowIfNull(theme), UiText, session.Questions);
            questionList.Selected += SelectQuestion;
            Root.Q("questionList").Add(questionList);
            SetResetPending(false);
            SetSaveStatus(string.Empty, false);
            RefreshQuestion();
        }

        /// <summary>
        ///     Shows the current persistence status independently of the answer result.
        /// </summary>
        /// <param name="message">The status text; an empty string clears it.</param>
        /// <param name="retry">Whether the retry action should be shown.</param>
        public void SetSaveStatus(string message, bool retry)
        {
            Root.Q<Label>("saveStatus").text = message;
            retrySave.style.display = retry ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>
        ///     Disables interaction while a confirmed reset is being saved and clears the confirmation state.
        /// </summary>
        /// <param name="value">Whether the reset operation is active.</param>
        public void SetResetPending(bool value)
        {
            resetConfirmationPending = false;
            Root.SetEnabled(!value);
            resetProgress.text = value ? UiText.Get(UiTextKeys.ProgressResetting) : UiText.Get(UiTextKeys.ProgressReset);
        }

        [Inject]
        private void Construct(ResourceManager resourceManager, IThemeProvider themeProvider, AudioPlayer audioPlayer, IUiText text)
        {
            uiText = text;
            resources = resourceManager;
            theme = themeProvider;
            player = audioPlayer;
        }

        /// <summary>
        ///     Shows the persisted answer for the selected question and starts its clip.
        /// </summary>
        /// <param name="question">The selected question in the current session.</param>
        private void SelectQuestion(QuizQuestion question)
        {
            selected = question;
            answer.SetValueWithoutNotify(question.Answer);
            RefreshQuestion();
            PlayAsync(question).Forget();
        }

        /// <summary>
        ///     Delegates evaluation to the question domain object and emits a snapshot only for a changed nonempty answer.
        /// </summary>
        private void Submit()
        {
            if (selected != null && selected.SubmitAnswer(answer.value))
            {
                ProgressChanged?.Invoke(selected.CaptureProgress());
            }

            RefreshQuestion();
        }

        private void SubmitOnEnter(KeyDownEvent evt)
        {
            if (evt.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
            {
                Submit();
                evt.StopPropagation();
            }
        }

        private void Repeat()
        {
            if (selected != null)
            {
                PlayAsync(selected).Forget();
            }
        }

        /// <summary>
        ///     Reveals the next available domain hint and emits a progress snapshot when it changes.
        /// </summary>
        private void RevealHint()
        {
            if (selected != null && selected.RevealHint())
            {
                ProgressChanged?.Invoke(selected.CaptureProgress());
            }

            RefreshQuestion();
        }

        private void Exit() => ExitRequested?.Invoke();

        private void RetrySave() => RetrySaveRequested?.Invoke();

        /// <summary>
        ///     Requires two presses before notifying the screen manager to reset durable progress.
        /// </summary>
        private void ConfirmReset()
        {
            if (resetConfirmationPending)
            {
                ResetRequested?.Invoke();
            }
            else
            {
                resetConfirmationPending = true;
                resetProgress.text = UiText.Get(UiTextKeys.ProgressConfirmReset);
            }
        }

        /// <summary>
        ///     Plays the selected question without letting completion of an outdated request replace current status; retains a matching prefetch lease until playback acquires its own.
        /// </summary>
        /// <param name="question">The question whose audio should play.</param>
        /// <returns>The asynchronous playback operation.</returns>
        private async UniTask PlayAsync(QuizQuestion question)
        {
            var version = ++audioRequest;
            var audio = NotInitializedException.ThrowIfNull(player);
            var status = Root.Q<Label>("playbackStatus");
            var key = question.Definition.AudioResourceKey;
            if (key != prefetchedKey)
            {
                ReleasePrefetch();
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                audio.Stop();
                status.text = UiText.Get(UiTextKeys.AudioUnavailable);
                return;
            }

            status.text = UiText.Get(UiTextKeys.AudioLoading);
            try
            {
                var handle = NotInitializedException.ThrowIfNull(resources).GetResource<AudioClip>(key);
                var playing = await audio.LoadAndPlayAsync(handle);
                if (version == audioRequest)
                {
                    ReleasePrefetch();
                    if (playing)
                    {
                        status.text = string.Empty;
                        PrefetchNext(question).Forget();
                    }
                }
            }
            catch (Exception exception)
            {
                if (version == audioRequest)
                {
                    ReleasePrefetch();
                    audio.Stop();
                    status.text = UiText.Get(UiTextKeys.AudioLoadFailed);
                    Debug.LogWarning(exception.Message);
                }
            }
        }

        /// <summary>
        ///     Attempts to retain one eligible short follow-up clip, releasing late or cancelled acquisitions without affecting playback.
        /// </summary>
        /// <param name="current">The question that is currently playing.</param>
        /// <returns>The optional asynchronous prefetch operation.</returns>
        private async UniTask PrefetchNext(QuizQuestion current)
        {
            var next = questionList?.FindNext(current);
            if (next == null)
            {
                return;
            }

            var key = next.Definition.AudioResourceKey;
            if (!ResourceManager.CanPrefetchAudio(key))
            {
                return;
            }

            using var request = new CancellationTokenSource();
            prefetch = request;
            prefetchedKey = key;
            try
            {
                var clip = await NotInitializedException.ThrowIfNull(resources).GetResource<AudioClip>(key).AcquireAsync(request.Token);
                if (prefetch == request && clip.Asset.length <= 120f && !request.IsCancellationRequested)
                {
                    prefetched = clip;
                }
                else
                {
                    clip.Dispose();
                }
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                Debug.Log($"Optional audio prefetch was unavailable: {exception.Message}");
            }
            finally
            {
                if (prefetch == request)
                {
                    prefetch = null;
                    if (prefetched == null)
                    {
                        prefetchedKey = null;
                    }
                }
            }
        }

        /// <summary>
        ///     Cancels optional prefetch and releases its independent lease without stopping active playback.
        /// </summary>
        private void ReleasePrefetch()
        {
            var request = prefetch;
            prefetch = null;
            prefetchedKey = null;
            request?.Cancel();
            prefetched?.Dispose();
            prefetched = null;
        }

        /// <summary>
        ///     Refreshes controls and artwork based on the domain state; solved status is independent of the last attempt.
        /// </summary>
        private void RefreshQuestion()
        {
            answer.SetEnabled(selected != null);
            submit.SetEnabled(selected != null);
            repeat.SetEnabled(selected != null);
            hint.SetEnabled(selected?.HasNextHint == true);
            Root.Q<Label>("answerPrompt").text = selected == null
                ? UiText.Get(UiTextKeys.QuizSelectQuestion)
                : selected.Definition.AskForExactName ? UiText.Get(UiTextKeys.QuizAskTitle) : UiText.Get(UiTextKeys.QuizAskSeries);
            Root.Q<Label>("answerResult").text = selected?.Result switch
            {
                AnswerResult.Correct => UiText.Get(UiTextKeys.QuizCorrect),
                AnswerResult.Close => UiText.Get(UiTextKeys.QuizClose),
                AnswerResult.Incorrect => UiText.Get(UiTextKeys.QuizIncorrect),
                _ => string.Empty,
            };
            Root.Q<Label>("revealedHints").text = selected == null
                ? string.Empty
                : string.Join("\n", selected.RevealedHints.Select((hint, index) => UiText.Get(UiTextKeys.QuizHintLine, index + 1, hint)));
            artwork?.ShowImage(selected?.IsSolved == true ? selected.Definition.ImageResourceKey : null);
            questionList?.Refresh(selected);
        }

        /// <summary>
        ///     Invalidates in-flight playback results and releases playback and prefetch resources.
        /// </summary>
        private void InvalidatePlayback()
        {
            audioRequest++;
            ReleasePrefetch();
            if (player != null)
            {
                player.Stop();
            }
        }

        /// <summary>
        ///     Detaches the virtualized presenter and its event subscription.
        /// </summary>
        private void ReleaseQuestions()
        {
            if (questionList != null)
            {
                questionList.Selected -= SelectQuestion;
                questionList.Dispose();
                questionList = null;
            }
        }

        /// <summary>
        ///     Releases playback, artwork and UI callbacks owned by the screen.
        /// </summary>
        private void OnDestroy()
        {
            InvalidatePlayback();
            ReleaseQuestions();
            artwork?.Dispose();
            if (initialized)
            {
                submit.clicked -= Submit;
                repeat.clicked -= Repeat;
                hint.clicked -= RevealHint;
                exit.clicked -= Exit;
                retrySave.clicked -= RetrySave;
                resetProgress.clicked -= ConfirmReset;
                answer.UnregisterCallback<KeyDownEvent>(SubmitOnEnter, TrickleDown.TrickleDown);
            }
        }
    }
}
