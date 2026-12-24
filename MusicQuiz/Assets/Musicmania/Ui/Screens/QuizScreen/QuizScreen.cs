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
    /// <remarks>
    ///     Answers give visual and sound feedback instead of text; unlocking the next round and a perfect round get a
    ///     full-screen celebration. While a clip plays, a blurred backdrop of notes glows behind the UI. The screen polls
    ///     the audio player to notice when a clip played to the end and then stops the record.
    /// </remarks>
    public sealed class QuizScreen : ScreenBase
    {
        private ResourceManager? resources;
        private IUiText? uiText;
        private AudioPlayer? player;
        private QuestionRoundPresenter? records;
        private QuizSession? session;
        private QuestionPackSummary? pack;
        private QuizQuestion? selected;
        private IVisualElementScheduledItem? playbackWatch;
        private MusicBackdrop backdrop = null!;
        private CelebrationLayer celebration = null!;
        private VisualElement staffArea = null!;
        private Label clef = null!;
        private VisualElement staffLines = null!;
        private TextField answer = null!;
        private Label answerRequirement = null!;
        private Button submit = null!;
        private Button hint = null!;
        private Button nextHint = null!;
        private Button exit = null!;
        private Button settings = null!;
        private Button retrySave = null!;
        private Button previousRound = null!;
        private Button nextRound = null!;
        private Button nextAction = null!;
        private Button skipDifficulty = null!;
        private Button mic = null!;
        private CancellationTokenSource? prefetch;
        private ResourceLease<AudioClip>? prefetched;
        private string? prefetchedKey;
        private int audioRequest;
        private int round;
        private bool playing;
        private bool loadingClip;
        private bool clipUnavailable;
        private bool hintsOpen;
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

        private AudioPlayer Player => NotInitializedException.ThrowIfNull(player);

        private IReadOnlyList<QuizQuestion> Questions => session?.Questions ?? Array.Empty<QuizQuestion>();

        /// <inheritdoc />
        public override void Hide()
        {
            InvalidatePlayback();
            backdrop.Active = false;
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
            answerRequirement = Root.Q<Label>("answerRequirement");
            submit = Root.Q<Button>("submit");
            hint = Root.Q<Button>("hint");
            nextHint = Root.Q<Button>("nextHint");
            exit = Root.Q<Button>("exit");
            settings = Root.Q<Button>("settings");
            retrySave = Root.Q<Button>("retrySave");
            previousRound = Root.Q<Button>("previousRound");
            nextRound = Root.Q<Button>("nextRound");
            nextAction = Root.Q<Button>("nextAction");
            skipDifficulty = Root.Q<Button>("skipDifficulty");
            mic = Root.Q<Button>("mic");
            staffArea = Root.Q("staffArea");
            clef = staffArea.Q<Label>(className: "clef");
            staffLines = staffArea.Q(className: "staff-lines");
            staffArea.RegisterCallback<GeometryChangedEvent>(OnStaffGeometryChanged);
            mic.Add(new LineIcon(LineIconKind.Microphone));
            mic.SetEnabled(false);

            submit.clicked += Submit;
            hint.clicked += ToggleHints;
            nextHint.clicked += RevealNextHint;
            exit.clicked += Exit;
            settings.clicked += OpenSettings;
            retrySave.clicked += RetrySave;
            previousRound.clicked += ShowPreviousRound;
            nextRound.clicked += ShowNextRound;
            nextAction.clicked += ShowLatestRound;
            skipDifficulty.clicked += ShowNextDifficulty;
            answer.RegisterCallback<KeyDownEvent>(SubmitOnEnter, TrickleDown.TrickleDown);
            UiText.LanguageChanged += ApplyTexts;
            EnableResponsiveLayout();
            playbackWatch = Root.schedule.Execute(WatchPlayback).Every(100);
            backdrop = new MusicBackdrop();
            Root.Q("shell").Insert(0, backdrop);
            celebration = new CelebrationLayer();
            Root.Add(celebration);
            initialized = true;
            ApplyTexts();
        }

        /// <summary>
        ///     Binds a restored session and opens the first round without opening a new progress session.
        /// </summary>
        /// <param name="summary">The selected pack summary.</param>
        /// <param name="quizSession">The existing or restored quiz session.</param>
        public void Bind(QuestionPackSummary summary, QuizSession quizSession)
        {
            ReleaseRecords();
            pack = summary;
            session = quizSession;
            selected = null;
            playing = false;
            hintsOpen = false;
            Root.Q<Label>("packTitle").text = summary.Name;

            records = new QuestionRoundPresenter(UiText, NotInitializedException.ThrowIfNull(resources));
            records.Selected += SelectQuestion;
            Root.Q("questionList").Add(records);
            records.FitStaff(staffArea.contentRect.size);
            SetResetPending(false);
            SetSaveStatus(string.Empty, false);
            // Always start on the first page; later rounds stay reachable with › and "Nächste 5".
            ShowRound(0);
        }

        /// <summary>
        ///     Shows the current persistence status independently of the answer feedback.
        /// </summary>
        /// <param name="message">The status text; an empty string clears it.</param>
        /// <param name="retry">Whether the retry action should be shown.</param>
        public void SetSaveStatus(string message, bool retry)
        {
            Root.Q<Label>("saveStatus").text = message;
            retrySave.style.display = retry ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>
        ///     Disables interaction while a confirmed reset is being saved.
        /// </summary>
        /// <param name="value">Whether the reset operation is active.</param>
        public void SetResetPending(bool value) => Root.SetEnabled(!value);

        private static void WithIcon(Button button, LineIconKind icon, string text)
        {
            button.Clear();
            button.Add(new LineIcon(icon));
            button.Add(new Label(text));
        }

        private static void WithCompactAction(Button button, string text, string symbol)
        {
            button.Clear();
            var label = new Label(text);
            label.AddToClassList("round-action-label");
            button.Add(label);
            button.Add(new LineIcon(LineIconKind.ChevronRight));
            var compact = new Label(symbol);
            compact.AddToClassList("round-action-symbol");
            button.Add(compact);
            button.tooltip = text;
        }

        private static void Flash(VisualElement element, string className, int milliseconds)
        {
            element.RemoveFromClassList(className);
            element.AddToClassList(className);
            element.schedule.Execute(() => element.RemoveFromClassList(className)).StartingIn(milliseconds);
        }

        private static void Shake(VisualElement element)
        {
            // USS has no keyframes; a short damped sine on the translation reads as a head shake.
            var started = Time.realtimeSinceStartup;
            IVisualElementScheduledItem? shake = null;
            shake = element.schedule.Execute(() =>
            {
                var age = Time.realtimeSinceStartup - started;
                if (age >= 0.4f)
                {
                    element.style.translate = new Translate(0f, 0f);
                    shake?.Pause();
                    return;
                }

                element.style.translate = new Translate(Mathf.Sin(age * 55f) * 8f * (1f - (age / 0.4f)), 0f);
            }).Every(16);
        }

        [Inject]
        private void Construct(ResourceManager resourceManager, AudioPlayer audioPlayer, IUiText text)
        {
            uiText = text;
            resources = resourceManager;
            player = audioPlayer;
        }

        private void ApplyTexts()
        {
            Root.Q<Label>("hintTitle").text = UiText.Get(UiTextKeys.QuizHintsTitle);
            WithIcon(submit, LineIconKind.Check, UiText.Get(UiTextKeys.QuizSubmit));
            WithIcon(hint, LineIconKind.Lightbulb, UiText.Get(UiTextKeys.QuizHint));
            submit.tooltip = UiText.Get(UiTextKeys.QuizSubmit);
            hint.tooltip = UiText.Get(UiTextKeys.QuizHint);
            WithIcon(nextHint, LineIconKind.Plus, UiText.Get(UiTextKeys.QuizNextHint));
            WithCompactAction(nextAction, UiText.Get(UiTextKeys.QuizLatestRound), "»");
            settings.Clear();
            settings.Add(new LineIcon(LineIconKind.Settings));
            settings.tooltip = UiText.Get(UiTextKeys.NavSettings);
            exit.tooltip = UiText.Get(UiTextKeys.QuizBack);
            mic.tooltip = UiText.Get(UiTextKeys.QuizMicUnavailable);
            retrySave.text = UiText.Get(UiTextKeys.ProgressRetrySave);
            if (session != null)
            {
                Refresh();
            }
        }

        private void ShowRound(int value)
        {
            var previous = round;
            round = Mathf.Clamp(value, 0, Mathf.Max(QuizRounds.Count(Questions) - 1, 0));
            selected = null;
            hintsOpen = false;
            InvalidatePlayback();
            answer.SetValueWithoutNotify(string.Empty);
            records?.Show(round, QuizRounds.Questions(Questions, round), QuizRounds.FirstNumber(Questions, round), Math.Sign(round - previous));
            Refresh();
        }

        private void OnStaffGeometryChanged(GeometryChangedEvent evt)
        {
            // The lines take half the staff height but not much more than the records, so a tall portrait staff
            // keeps the landscape proportions instead of spreading the lines far apart.
            var size = evt.newRect.size;
            var linesHeight = Mathf.Min(size.y * 0.5f, QuestionRoundPresenter.RecordDiameter(size) * 1.6f);
            var margin = Mathf.Max(0f, (size.y - linesHeight) / 2f);
            staffLines.style.top = margin;
            staffLines.style.bottom = margin;
            clef.style.fontSize = Mathf.Clamp(linesHeight * 1.3f, 20f, 122f);
            records?.FitStaff(size);
        }

        private void ShowPreviousRound()
        {
            var previous = QuizRounds.NearestUnlocked(Questions, round, -1);
            if (previous >= 0)
            {
                ShowRound(previous);
            }
        }

        private void ShowNextRound()
        {
            // The arrow moves exactly one round (five questions) on; it is disabled while that round is locked.
            if (QuizRounds.IsUnlocked(Questions, round + 1))
            {
                ShowRound(round + 1);
            }
        }

        private void ShowLatestRound() => ShowRound(QuizRounds.HighestUnlocked(Questions));

        private void ShowNextDifficulty()
        {
            var target = QuizRounds.NextDifficultyRound(Questions, round);
            if (QuizRounds.IsUnlocked(Questions, target))
            {
                ShowRound(target);
            }
        }

        private string DifficultyName(QuestionDifficulty difficulty) => UiText.Get(difficulty switch
        {
            QuestionDifficulty.VeryEasy => UiTextKeys.QuizDifficultyVeryEasy,
            QuestionDifficulty.Easy => UiTextKeys.QuizDifficultyEasy,
            QuestionDifficulty.Medium => UiTextKeys.QuizDifficultyMedium,
            QuestionDifficulty.Hard => UiTextKeys.QuizDifficultyHard,
            _ => UiTextKeys.QuizDifficultyVeryHard,
        });

        /// <summary>
        ///     Shows the difficulty of the current round, its progress towards the next difficulty and, once that is
        ///     unlocked, the button that skips to it.
        /// </summary>
        private void RefreshDifficulty()
        {
            var row = Root.Q("difficultyRow");
            var difficulty = QuizRounds.Difficulty(Questions, round);
            row.style.display = difficulty == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (difficulty is not { } current)
            {
                return;
            }

            var progress = QuizRounds.Progress(Questions, current);
            var nextRound = QuizRounds.NextDifficultyRound(Questions, round);
            var next = nextRound >= 0 ? QuizRounds.Difficulty(Questions, nextRound) : null;
            var name = Root.Q<Label>("difficultyName");
            name.text = DifficultyName(current);
            foreach (var value in (QuestionDifficulty[])Enum.GetValues(typeof(QuestionDifficulty)))
            {
                name.EnableInClassList("difficulty--" + value.ToString().ToLowerInvariant(), value == current);
            }

            var share = progress.Total == 0 ? 0f : progress.Solved / (float)progress.Total;
            Root.Q("difficultyFill").style.width = Length.Percent(share * 100f);
            var mark = Root.Q("difficultyMark");
            mark.style.display = next == null ? DisplayStyle.None : DisplayStyle.Flex;
            mark.style.left = Length.Percent(progress.Total == 0 ? 0f : progress.Required * 100f / progress.Total);
            var reached = next != null && QuizRounds.IsUnlocked(Questions, nextRound);
            row.EnableInClassList("reached", reached || (next == null && progress.Solved == progress.Total));

            var info = Root.Q<Label>("difficultyInfo");
            if (next is not { } following)
            {
                info.text = UiText.Get(UiTextKeys.MenuPackProgress, progress.Solved, progress.Total);
            }
            else if (reached)
            {
                info.text = UiText.Get(UiTextKeys.QuizDifficultyUnlocked, DifficultyName(following));
            }
            else
            {
                info.text = UiText.Get(UiTextKeys.QuizDifficultyProgress, progress.Solved, progress.Required, DifficultyName(following));
            }

            skipDifficulty.style.display = reached ? DisplayStyle.Flex : DisplayStyle.None;
            if (reached && next is { } target)
            {
                WithCompactAction(skipDifficulty, UiText.Get(UiTextKeys.QuizSkipDifficulty, DifficultyName(target)), "↑");
            }
        }

        private void SelectQuestion(QuizQuestion question)
        {
            if (selected == question)
            {
                // A second click on the selected record toggles playback, as in the prototype.
                if (playing)
                {
                    Player.Pause();
                    playing = false;
                }
                else if (Player.IsPaused)
                {
                    Player.Resume();
                    playing = true;
                }
                else
                {
                    records?.ResetRotation(question);
                    PlayAsync(question).Forget();
                }

                Refresh();
                return;
            }

            selected = question;
            hintsOpen = question.RevealedHints.Count > 0;
            answer.SetValueWithoutNotify(question.Answer);
            InvalidatePlayback();
            PlayAsync(question).Forget();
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
                Shake(answer);
                return;
            }

            var unlockedBefore = QuizRounds.Unlocked(Questions);
            if (selected.SubmitAnswer(answer.value))
            {
                ProgressChanged?.Invoke(selected.CaptureProgress());
            }

            var result = selected.Result;
            if (result == AnswerResult.Correct)
            {
                InvalidatePlayback();
                Flash(answer, "input-good", 900);
                CelebrateRound(unlockedBefore);
            }
            else if (result == AnswerResult.Close)
            {
                Player.PlayEffect(FeedbackTones.Close);
                Flash(answer, "input-near", 900);
            }
            else
            {
                Player.PlayEffect(FeedbackTones.Wrong);
                Flash(answer, "input-bad", 900);
                Shake(answer);
            }

            records?.Celebrate(selected, result);
            Refresh();
        }

        /// <summary>
        ///     Plays the full-screen celebration when a correct answer completes the round or unlocks the next one, and
        ///     the normal correct tone otherwise.
        /// </summary>
        /// <param name="unlockedBefore">The unlocked flags of all rounds before the answer.</param>
        private void CelebrateRound(bool[] unlockedBefore)
        {
            var roundQuestions = QuizRounds.Questions(Questions, round);
            var unlockedNow = QuizRounds.Unlocked(Questions);
            var opened = Enumerable.Range(0, unlockedNow.Length).Where(index => unlockedNow[index] && (index >= unlockedBefore.Length || !unlockedBefore[index])).ToList();
            var newDifficulty = opened
                .Where(index => index > 0 && QuizRounds.Difficulty(Questions, index) != QuizRounds.Difficulty(Questions, index - 1))
                .Select(index => QuizRounds.Difficulty(Questions, index))
                .FirstOrDefault();
            if (newDifficulty is { } difficulty)
            {
                // Reaching the next difficulty is the biggest moment, so it gets the big celebration.
                Player.PlayEffect(FeedbackTones.Perfect);
                celebration.Rain(UiText.Get(UiTextKeys.QuizDifficultyBanner, DifficultyName(difficulty)));
            }
            else if (QuizRounds.Solved(Questions, round) == roundQuestions.Count)
            {
                Player.PlayEffect(FeedbackTones.Perfect);
                celebration.Rain(UiText.Get(UiTextKeys.QuizPerfect, roundQuestions.Count));
            }
            else if (opened.Count > 0)
            {
                Player.PlayEffect(FeedbackTones.Unlocked);
                celebration.Burst(UiText.Get(UiTextKeys.QuizUnlocked));
            }
            else
            {
                Player.PlayEffect(FeedbackTones.Correct);
            }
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

        private void OpenSettings()
        {
            var panel = new SettingsPresenter(UiText, pack?.Name, false);
            panel.ResetPackRequested += () =>
            {
                panel.Close();
                ConfirmDialog.Show(
                    Root.Q("shell"),
                    UiText.Get(UiTextKeys.ProgressResetQuestion, pack?.Name ?? string.Empty),
                    UiText.Get(UiTextKeys.DialogYes),
                    UiText.Get(UiTextKeys.DialogNo),
                    () => ResetRequested?.Invoke());
            };
            Root.Q("shell").Add(panel);
        }

        private void WatchPlayback()
        {
            // A clip that played to the end stops the record and resets its rotation; it stays selected.
            if (playing && !loadingClip && player != null && !player.IsPlaying && !player.IsPaused && selected != null)
            {
                playing = false;
                records?.ResetRotation(selected);
                Refresh();
            }
        }

        private void Refresh()
        {
            var questions = Questions;
            var required = QuizRounds.Required(questions, round);
            var solved = QuizRounds.Solved(questions, round);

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

            RefreshDifficulty();
            previousRound.SetEnabled(QuizRounds.NearestUnlocked(questions, round, -1) >= 0);
            nextRound.SetEnabled(QuizRounds.IsUnlocked(questions, round + 1));
            nextAction.style.display = QuizRounds.HighestUnlocked(questions) > round ? DisplayStyle.Flex : DisplayStyle.None;
            records?.Refresh(selected, playing, clipUnavailable);
            backdrop.Active = playing && !clipUnavailable;

            var locked = selected == null || selected.IsSolved;
            answer.SetEnabled(!locked);
            submit.SetEnabled(!locked);
            hint.SetEnabled(selected != null && (selected.RevealedHints.Count > 0 || selected.HasNextHint));
            var askForExactName = selected?.Definition.AskForExactName != false;
            answerRequirement.style.display = selected == null ? DisplayStyle.None : DisplayStyle.Flex;
            answerRequirement.text = UiText.Get(askForExactName ? UiTextKeys.QuizAnswerExact : UiTextKeys.QuizAnswerSeries);
            answer.textEdition.placeholder = !askForExactName
                ? UiText.Get(UiTextKeys.QuizPlaceholderSeries)
                : UiText.Get(UiTextKeys.QuizPlaceholderTitle);
            answer.EnableInClassList("solved", selected?.IsSolved == true);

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
            var key = question.Definition.AudioResourceKey;
            if (key != prefetchedKey)
            {
                ReleasePrefetch();
            }

            clipUnavailable = false;
            if (string.IsNullOrWhiteSpace(key))
            {
                Player.Stop();
                playing = false;
                clipUnavailable = true;
                Refresh();
                return;
            }

            playing = true;
            loadingClip = true;
            Refresh();
            try
            {
                var handle = NotInitializedException.ThrowIfNull(resources).GetResource<AudioClip>(key);
                var started = await Player.LoadAndPlayAsync(handle);
                if (version == audioRequest)
                {
                    loadingClip = false;
                    ReleasePrefetch();
                    playing = started;
                    Refresh();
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
                    loadingClip = false;
                    ReleasePrefetch();
                    Player.Stop();
                    playing = false;
                    clipUnavailable = true;
                    Refresh();
                    Debug.LogWarning(exception.Message);
                }
            }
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
            loadingClip = false;
            clipUnavailable = false;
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
                playbackWatch?.Pause();
                submit.clicked -= Submit;
                staffArea.UnregisterCallback<GeometryChangedEvent>(OnStaffGeometryChanged);
                hint.clicked -= ToggleHints;
                nextHint.clicked -= RevealNextHint;
                exit.clicked -= Exit;
                settings.clicked -= OpenSettings;
                retrySave.clicked -= RetrySave;
                previousRound.clicked -= ShowPreviousRound;
                nextRound.clicked -= ShowNextRound;
                nextAction.clicked -= ShowLatestRound;
                skipDifficulty.clicked -= ShowNextDifficulty;
                answer.UnregisterCallback<KeyDownEvent>(SubmitOnEnter, TrickleDown.TrickleDown);
                UiText.LanguageChanged -= ApplyTexts;
            }
        }
    }
}
