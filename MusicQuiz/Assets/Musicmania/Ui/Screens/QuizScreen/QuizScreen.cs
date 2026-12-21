#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.Data.Categories;
using Musicmania.Exceptions;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Presenter;
using Musicmania.Ui.Theming;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace Musicmania.Ui.Screens
{
    /// <summary>Displays the active quiz session and forwards player actions.</summary>
    public sealed class QuizScreen : ScreenBase
    {
        private ResourceManager? resources;
        private IThemeProvider? theme;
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

        /// <summary>Raised when the player returns to the main menu.</summary>
        public event Action? ExitRequested;

        internal event Action<QuestionProgress>? ProgressChanged;

        internal event Action? RetrySaveRequested;

        internal event Action? ResetRequested;

        /// <inheritdoc />
        public override void Hide()
        {
            InvalidatePlayback();
            ReleaseQuestions();
            artwork?.Dispose();
            selected = null;
            base.Hide();
        }

        internal void Initialize()
        {
            answer = Root.Q<TextField>("answer");
            submit = Root.Q<Button>("submit");
            repeat = Root.Q<Button>("repeat");
            hint = Root.Q<Button>("hint");
            exit = Root.Q<Button>("exit");
            retrySave = Root.Q<Button>("retrySave");
            resetProgress = Root.Q<Button>("resetProgress");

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

        internal void Bind(CategoryData category, QuizSession session)
        {
            ReleaseQuestions();
            selected = null;
            answer.SetValueWithoutNotify(string.Empty);
            Root.Q<Label>("categoryTitle").text = category.Name;
            Root.Q<Label>("playbackStatus").text = string.Empty;

            questionList = new QuestionListPresenter(NotInitializedException.ThrowIfNull(theme), session.Questions);
            questionList.Selected += SelectQuestion;
            Root.Q("questionList").Add(questionList);
            SetResetPending(false);
            SetSaveStatus(string.Empty, false);
            RefreshQuestion();
        }

        internal void SetSaveStatus(string message, bool retry)
        {
            Root.Q<Label>("saveStatus").text = message;
            retrySave.style.display = retry ? DisplayStyle.Flex : DisplayStyle.None;
        }

        internal void SetResetPending(bool value)
        {
            resetConfirmationPending = false;
            Root.SetEnabled(!value);
            resetProgress.text = value ? "Wird zurückgesetzt …" : "Fortschritt zurücksetzen";
        }

        [Inject]
        private void Construct(ResourceManager resourceManager, IThemeProvider themeProvider, AudioPlayer audioPlayer)
        {
            resources = resourceManager;
            theme = themeProvider;
            player = audioPlayer;
        }

        private void SelectQuestion(QuizQuestion question)
        {
            selected = question;
            answer.SetValueWithoutNotify(question.Answer);
            RefreshQuestion();
            PlayAsync(question).Forget();
        }

        private void Submit()
        {
            if (selected != null && !string.IsNullOrWhiteSpace(answer.value) && selected.Answer != answer.value.Trim())
            {
                selected.SubmitAnswer(answer.value);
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

        private void RevealHint()
        {
            if (selected?.HasNextHint == true)
            {
                selected.RevealHint();
                ProgressChanged?.Invoke(selected.CaptureProgress());
            }
            RefreshQuestion();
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
                resetProgress.text = "Zurücksetzen bestätigen";
            }
        }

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
                status.text = "Für diese Frage ist kein Clip verfügbar.";
                return;
            }

            status.text = "Clip wird geladen …";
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
                    status.text = "Der Clip konnte nicht geladen werden.";
                    Debug.LogWarning(exception.Message);
                }
            }
        }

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

        private void ReleasePrefetch()
        {
            var request = prefetch;
            prefetch = null;
            prefetchedKey = null;
            request?.Cancel();
            prefetched?.Dispose();
            prefetched = null;
        }

        private void RefreshQuestion()
        {
            answer.SetEnabled(selected != null);
            submit.SetEnabled(selected != null);
            repeat.SetEnabled(selected != null);
            hint.SetEnabled(selected?.HasNextHint == true);
            Root.Q<Label>("answerPrompt").text = selected == null
                ? "Frage auswählen"
                : selected.Definition.AskForExactName ? "Gesucht ist der Titel." : "Gesucht ist die Reihe.";
            Root.Q<Label>("answerResult").text = selected?.Result switch
            {
                AnswerResult.Correct => "Richtig",
                AnswerResult.Close => "Fast richtig",
                AnswerResult.Incorrect => "Falsch",
                _ => string.Empty,
            };
            Root.Q<Label>("currentHint").text = selected?.CurrentHint ?? string.Empty;
            artwork?.ShowImage(selected?.IsSolved == true ? selected.Definition.ImageResourceKey : null);
            questionList?.Refresh(selected);
        }

        private void InvalidatePlayback()
        {
            audioRequest++;
            ReleasePrefetch();
            if (player != null)
            {
                player.Stop();
            }
        }

        private void ReleaseQuestions()
        {
            if (questionList != null)
            {
                questionList.Selected -= SelectQuestion;
                questionList.Dispose();
                questionList = null;
            }
        }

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
