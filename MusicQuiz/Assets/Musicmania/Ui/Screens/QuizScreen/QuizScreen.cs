#nullable enable

using System;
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
        private int audioRequest;
        private bool initialized;

        /// <summary>Raised when the player returns to the main menu.</summary>
        public event Action? ExitRequested;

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

            submit.clicked += Submit;
            repeat.clicked += Repeat;
            hint.clicked += RevealHint;
            exit.clicked += Exit;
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
            Root.Q<ScrollView>("questionList").Add(questionList);
            RefreshQuestion();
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
            selected?.SubmitAnswer(answer.value);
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
            selected?.RevealHint();
            RefreshQuestion();
        }

        private void Exit() => ExitRequested?.Invoke();

        private async UniTask PlayAsync(QuizQuestion question)
        {
            var version = ++audioRequest;
            var audio = NotInitializedException.ThrowIfNull(player);
            var status = Root.Q<Label>("playbackStatus");
            var key = question.Definition.AudioResourceKey;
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
                if (await audio.LoadAndPlayAsync(handle) && version == audioRequest)
                {
                    status.text = string.Empty;
                }
            }
            catch (Exception exception)
            {
                if (version == audioRequest)
                {
                    audio.Stop();
                    status.text = "Der Clip konnte nicht geladen werden.";
                    Debug.LogWarning(exception.Message);
                }
            }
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
            artwork?.ShowImage(selected?.Result == AnswerResult.Correct ? selected.Definition.ImageResourceKey : null);
            questionList?.Refresh(selected);
        }

        private void InvalidatePlayback()
        {
            audioRequest++;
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
                answer.UnregisterCallback<KeyDownEvent>(SubmitOnEnter, TrickleDown.TrickleDown);
            }
        }
    }
}
