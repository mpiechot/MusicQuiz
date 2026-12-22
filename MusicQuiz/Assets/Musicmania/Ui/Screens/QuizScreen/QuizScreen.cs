#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.Exceptions;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Localization;
using Musicmania.Ui.Presenter;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace Musicmania.Ui.Screens
{
    /// <summary>
    ///     Displays the active quiz session as rounds of five records and forwards player actions, following the UI
    ///     prototype in Documentations/Musicmania-UI.html.
    /// </summary>
    public sealed class QuizScreen : ScreenBase
    {
        private ResourceManager? resources;
        private IUiText? uiText;
        private AudioPlayer? player;
        private QuestionRoundPresenter? records;
        private QuizSession? session;
        private QuizQuestion? selected;
        private TextField answer = null!;
        private Button submit = null!;
        private Button hint = null!;
        private Button nextHint = null!;
        private Button exit = null!;
        private Button retrySave = null!;
        private Button resetProgress = null!;
        private Button previousRound = null!;
        private Button nextRound = null!;
        private Button nextAction = null!;
        private Button mic = null!;
        private Label feedback = null!;
        private CancellationTokenSource? prefetch;
        private ResourceLease<AudioClip>? prefetched;
        private string? prefetchedKey;
        private string playbackStatus = string.Empty;
        private int audioRequest;
        private int round;
        private bool playing;
        private bool hintsOpen;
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

        private IReadOnlyList<QuizQuestion> Questions => session?.Questions ?? Array.Empty<QuizQuestion>();

        /// <inheritdoc />
        public override void Hide()
        {
            InvalidatePlayback();
            ReleaseRecords();
            selected = null;
            session = null;
            base.Hide();
        }

        /// <summary>
        ///     Binds the required UI controls and subscribes once to their interaction events.
        /// </summary>
        public void Initialize()
        {
            answer = Root.Q<TextField>("answer");
            submit = Root.Q<Button>("submit");
            hint = Root.Q<Button>("hint");
            nextHint = Root.Q<Button>("nextHint");
            exit = Root.Q<Button>("exit");
            retrySave = Root.Q<Button>("retrySave");
            resetProgress = Root.Q<Button>("resetProgress");
            previousRound = Root.Q<Button>("previousRound");
            nextRound = Root.Q<Button>("nextRound");
            nextAction = Root.Q<Button>("nextAction");
            mic = Root.Q<Button>("mic");
            feedback = Root.Q<Label>("answerResult");

            Root.Q<Label>("location").text = UiText.Get(UiTextKeys.QuizLocation);
            Root.Q<Label>("stageTitle").text = UiText.Get(UiTextKeys.QuizPickMelody);
            Root.Q<Label>("answerTitle").text = UiText.Get(UiTextKeys.QuizAnswerTitle);
            Root.Q<Label>("hintTitle").text = UiText.Get(UiTextKeys.QuizHintsTitle);
            WithIcon(exit, LineIconKind.ArrowLeft, UiText.Get(UiTextKeys.QuizBack));
            WithIcon(submit, LineIconKind.Check, UiText.Get(UiTextKeys.QuizSubmit));
            WithIcon(hint, LineIconKind.Lightbulb, UiText.Get(UiTextKeys.QuizHint));
            WithIcon(nextHint, LineIconKind.Plus, UiText.Get(UiTextKeys.QuizNextHint));
            nextAction.Add(new Label(UiText.Get(UiTextKeys.QuizNextRound)));
            nextAction.Add(new LineIcon(LineIconKind.ChevronRight));
            mic.Add(new LineIcon(LineIconKind.Microphone));
            mic.tooltip = UiText.Get(UiTextKeys.QuizMicUnavailable);
            mic.SetEnabled(false);
            retrySave.text = UiText.Get(UiTextKeys.ProgressRetrySave);
            resetProgress.text = UiText.Get(UiTextKeys.ProgressReset);

            submit.clicked += Submit;
            hint.clicked += ToggleHints;
            nextHint.clicked += RevealNextHint;
            exit.clicked += Exit;
            retrySave.clicked += RetrySave;
            resetProgress.clicked += ConfirmReset;
            previousRound.clicked += ShowPreviousRound;
            nextRound.clicked += ShowNextRound;
            nextAction.clicked += ShowNextRound;
            answer.RegisterCallback<KeyDownEvent>(SubmitOnEnter, TrickleDown.TrickleDown);
            initialized = true;
        }

        /// <summary>
        ///     Binds a restored session and opens the highest unlocked round without opening a new progress session.
        /// </summary>
        /// <param name="pack">The selected pack summary.</param>
        /// <param name="quizSession">The existing or restored quiz session.</param>
        public void Bind(QuestionPackSummary pack, QuizSession quizSession)
        {
            ReleaseRecords();
            session = quizSession;
            selected = null;
            playing = false;
            hintsOpen = false;
            Root.Q<Label>("packTitle").text = pack.Name;

            records = new QuestionRoundPresenter(UiText);
            records.Selected += SelectQuestion;
            Root.Q("questionList").Add(records);
            SetResetPending(false);
            SetSaveStatus(string.Empty, false);
            ShowRound(QuizRounds.HighestUnlocked(quizSession.Questions));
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

        private static void WithIcon(Button button, LineIconKind icon, string text)
        {
            button.Clear();
            button.Add(new LineIcon(icon));
            button.Add(new Label(text));
        }

        [Inject]
        private void Construct(ResourceManager resourceManager, AudioPlayer audioPlayer, IUiText text)
        {
            uiText = text;
            resources = resourceManager;
            player = audioPlayer;
        }

        private void ShowRound(int value)
        {
            round = Mathf.Clamp(value, 0, Mathf.Max(QuizRounds.Count(Questions.Count) - 1, 0));
            selected = null;
            hintsOpen = false;
            InvalidatePlayback();
            answer.SetValueWithoutNotify(string.Empty);
            SetFeedback(UiText.Get(UiTextKeys.QuizStart), string.Empty);
            records?.Show(round, QuizRounds.Questions(Questions, round));
            Refresh();
        }

        private void ShowPreviousRound() => ShowRound(round - 1);

        private void ShowNextRound()
        {
            if (round < QuizRounds.HighestUnlocked(Questions))
            {
                ShowRound(round + 1);
            }
        }

        private void SelectQuestion(QuizQuestion question)
        {
            var audio = NotInitializedException.ThrowIfNull(player);
            if (selected == question && !question.IsSolved)
            {
                // A second click on the selected record toggles playback, as in the prototype.
                if (playing)
                {
                    audio.Pause();
                    playing = false;
                }
                else if (audio.IsPaused)
                {
                    audio.Resume();
                    playing = true;
                }
                else
                {
                    PlayAsync(question).Forget();
                }

                Refresh();
                return;
            }

            selected = question;
            hintsOpen = question.RevealedHints.Count > 0;
            answer.SetValueWithoutNotify(question.Answer);
            SetFeedback(UiText.Get(question.IsSolved ? UiTextKeys.QuizAlreadySolved : UiTextKeys.QuizSelected), question.IsSolved ? "good" : string.Empty);
            if (question.IsSolved)
            {
                InvalidatePlayback();
            }
            else
            {
                PlayAsync(question).Forget();
            }

            Refresh();
        }

        private void Submit()
        {
            if (selected == null || selected.IsSolved)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(answer.value))
            {
                SetFeedback(UiText.Get(UiTextKeys.QuizEnterAnswer), "near");
                return;
            }

            if (selected.SubmitAnswer(answer.value))
            {
                ProgressChanged?.Invoke(selected.CaptureProgress());
            }

            switch (selected.Result)
            {
                case AnswerResult.Correct:
                    SetFeedback(UiText.Get(UiTextKeys.QuizCorrect, selected.Definition.Solution), "good");
                    InvalidatePlayback();
                    break;
                case AnswerResult.Close:
                    SetFeedback(UiText.Get(UiTextKeys.QuizClose), "near");
                    break;
                default:
                    SetFeedback(UiText.Get(UiTextKeys.QuizIncorrect), "bad");
                    break;
            }

            Refresh();
        }

        private void SubmitOnEnter(KeyDownEvent evt)
        {
            if (evt.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
            {
                Submit();
                evt.StopPropagation();
            }
        }

        private void ToggleHints()
        {
            if (selected == null)
            {
                return;
            }

            hintsOpen = !hintsOpen;
            if (hintsOpen && selected.RevealedHints.Count == 0)
            {
                RevealNextHint();
                return;
            }

            Refresh();
        }

        private void RevealNextHint()
        {
            if (selected != null && selected.RevealHint())
            {
                ProgressChanged?.Invoke(selected.CaptureProgress());
            }

            Refresh();
        }

        private void Exit() => ExitRequested?.Invoke();

        private void RetrySave() => RetrySaveRequested?.Invoke();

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

        private void SetFeedback(string message, string state)
        {
            feedback.text = message;
            feedback.EnableInClassList("good", state == "good");
            feedback.EnableInClassList("near", state == "near");
            feedback.EnableInClassList("bad", state == "bad");
        }

        private void Refresh()
        {
            var questions = Questions;
            var roundCount = QuizRounds.Count(questions.Count);
            var unlocked = QuizRounds.HighestUnlocked(questions);
            var roundQuestions = QuizRounds.Questions(questions, round);
            var required = QuizRounds.Required(questions, round);
            var solved = QuizRounds.Solved(questions, round);

            Root.Q<Label>("roundLabel").text = roundQuestions.Count == 0
                ? string.Empty
                : UiText.Get(UiTextKeys.QuizRound, roundQuestions[0].Number, roundQuestions[roundQuestions.Count - 1].Number);
            Root.Q<Label>("progressInfo").text = UiText.Get(UiTextKeys.QuizRoundProgress, Mathf.Min(solved, required), required);
            var track = Root.Q("progressTrack");
            track.Clear();
            for (var step = 0; step < required; step++)
            {
                var bar = new VisualElement();
                bar.AddToClassList("progress-step");
                bar.EnableInClassList("filled", step < solved);
                track.Add(bar);
            }

            previousRound.SetEnabled(round > 0);
            nextRound.SetEnabled(round < unlocked);
            nextAction.style.display = round < unlocked ? DisplayStyle.Flex : DisplayStyle.None;
            Root.Q<Label>("requirement").text = round < unlocked
                ? UiText.Get(UiTextKeys.QuizNextUnlocked)
                : round == roundCount - 1
                    ? solved >= required ? UiText.Get(UiTextKeys.QuizPackComplete) : UiText.Get(UiTextKeys.QuizRemaining, required - solved)
                    : UiText.Get(UiTextKeys.QuizRequirement, required);

            records?.Refresh(selected, playing, playbackStatus);

            var locked = selected == null || selected.IsSolved;
            answer.SetEnabled(!locked);
            submit.SetEnabled(!locked);
            hint.SetEnabled(selected != null && (selected.RevealedHints.Count > 0 || selected.HasNextHint));
            answer.textEdition.placeholder = selected?.Definition.AskForExactName == false
                ? UiText.Get(UiTextKeys.QuizPlaceholderSeries)
                : UiText.Get(UiTextKeys.QuizPlaceholderTitle);
            Root.Q<Label>("answerCurrent").text = selected == null
                ? UiText.Get(UiTextKeys.QuizNoSelection)
                : UiText.Get(UiTextKeys.QuizQuestionNumber, selected.Number);

            var open = hintsOpen && selected != null;
            Root.Q("hintSide").style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            Root.Q("answerBox").EnableInClassList("with-hints", open);
            var list = Root.Q("revealedHints");
            list.Clear();
            if (open && selected != null)
            {
                Root.Q<Label>("hintCount").text = UiText.Get(UiTextKeys.QuizHintCount, selected.RevealedHints.Count, selected.HintCount);
                foreach (var (text, index) in selected.RevealedHints.Select((text, index) => (text, index)))
                {
                    var row = new VisualElement();
                    row.AddToClassList("hint");
                    var number = new Label((index + 1).ToString());
                    number.AddToClassList("num");
                    row.Add(number);
                    var label = new Label(text);
                    label.AddToClassList("hint-text");
                    row.Add(label);
                    list.Add(row);
                }

                nextHint.SetEnabled(selected.HasNextHint && !selected.IsSolved);
            }
        }

        private async UniTask PlayAsync(QuizQuestion question)
        {
            var version = ++audioRequest;
            var audio = NotInitializedException.ThrowIfNull(player);
            var key = question.Definition.AudioResourceKey;
            if (key != prefetchedKey)
            {
                ReleasePrefetch();
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                audio.Stop();
                playing = false;
                SetPlaybackStatus(UiText.Get(UiTextKeys.AudioUnavailable));
                return;
            }

            playing = true;
            SetPlaybackStatus(UiText.Get(UiTextKeys.AudioLoading));
            try
            {
                var handle = NotInitializedException.ThrowIfNull(resources).GetResource<AudioClip>(key);
                var started = await audio.LoadAndPlayAsync(handle);
                if (version == audioRequest)
                {
                    ReleasePrefetch();
                    playing = started;
                    SetPlaybackStatus(string.Empty);
                    if (started)
                    {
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
                    playing = false;
                    SetPlaybackStatus(UiText.Get(UiTextKeys.AudioLoadFailed));
                    Debug.LogWarning(exception.Message);
                }
            }
        }

        private void SetPlaybackStatus(string status)
        {
            playbackStatus = status;
            Refresh();
        }

        private async UniTask PrefetchNext(QuizQuestion current)
        {
            var questions = Questions;
            var index = questions.ToList().IndexOf(current);
            var next = index >= 0 && index + 1 < questions.Count ? questions[index + 1] : null;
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

        private void ReleasePrefetch()
        {
            var request = prefetch;
            prefetch = null;
            prefetchedKey = null;
            request?.Cancel();
            prefetched?.Dispose();
            prefetched = null;
        }

        private void InvalidatePlayback()
        {
            audioRequest++;
            playing = false;
            playbackStatus = string.Empty;
            ReleasePrefetch();
            if (player != null)
            {
                player.Stop();
            }
        }

        private void ReleaseRecords()
        {
            if (records != null)
            {
                records.Selected -= SelectQuestion;
                records.Dispose();
                records = null;
            }
        }

        private void OnDestroy()
        {
            InvalidatePlayback();
            ReleaseRecords();
            if (initialized)
            {
                submit.clicked -= Submit;
                hint.clicked -= ToggleHints;
                nextHint.clicked -= RevealNextHint;
                exit.clicked -= Exit;
                retrySave.clicked -= RetrySave;
                resetProgress.clicked -= ConfirmReset;
                previousRound.clicked -= ShowPreviousRound;
                nextRound.clicked -= ShowNextRound;
                nextAction.clicked -= ShowNextRound;
                answer.UnregisterCallback<KeyDownEvent>(SubmitOnEnter, TrickleDown.TrickleDown);
            }
        }
    }
}
