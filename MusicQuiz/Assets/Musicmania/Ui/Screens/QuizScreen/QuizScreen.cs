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
using Musicmania.Utils;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace Musicmania.Ui.Screens
{
    /// <summary>
    /// Displays the active category and binds the quiz session to the answer controls.
    /// </summary>
    public sealed class QuizScreen : ScreenBase
    {
        [SerializeField]
        private UIDocument? document;

        private readonly CancellableTaskCollection tasks = new();
        private IQuizCatalog? catalog;
        private IThemeProvider? themeProvider;
        private ResourceManager? resourceManager;
        private AudioPlayer? audioPlayer;
        private QuizScreenNavigationComposite? navigation;
        private QuestionListPresenter? questionList;
        private TextInputControl? answerInput;
        private Label? answerFeedback;
        private QuizSession? session;

        public event Action? ExitRequested;

        [Inject]
        public void Construct(
            IQuizCatalog catalog,
            IThemeProvider themeProvider,
            ResourceManager resourceManager,
            AudioPlayer audioPlayer)
        {
            this.catalog = catalog;
            this.themeProvider = themeProvider;
            this.resourceManager = resourceManager;
            this.audioPlayer = audioPlayer;
        }

        public void Show(CategoryData category)
        {
            base.Show();
            var root = SerializeFieldNotAssignedException.ThrowIfNull(document).rootVisualElement;
            root.Q<Label>("categoryTitle").text = category.Name;

            var theme = NotInitializedException.ThrowIfNull(themeProvider);
            navigation = new QuizScreenNavigationComposite(theme, root.Q("quizScreenNavigation"), () => ExitRequested?.Invoke());

            answerInput = new TextInputControl();
            answerInput.SetEnabled(false);
            answerInput.OnTextChanged += OnAnswerChanged;
            root.Q("answerInputRoot").Add(answerInput);
            answerFeedback = root.Q<Label>("answerFeedback");

            tasks.StartExecution(token => LoadQuestionsAsync(category, root.Q("questionList"), token));
        }

        private async UniTask LoadQuestionsAsync(CategoryData category, VisualElement parent, CancellationToken cancellationToken)
        {
            var questions = await NotInitializedException.ThrowIfNull(catalog).LoadQuestionsAsync(category, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            session = new QuizSession(category.Name, questions);
            questionList = new QuestionListPresenter(
                NotInitializedException.ThrowIfNull(themeProvider),
                parent,
                session.Questions);
            questionList.QuestionSelected += OnQuestionSelected;
        }

        private void OnQuestionSelected(int index)
        {
            var quiz = NotInitializedException.ThrowIfNull(session);
            quiz.SelectQuestion(index);
            var input = NotInitializedException.ThrowIfNull(answerInput);
            input.SetEnabled(true);
            input.Text = quiz.LastAnswer;
            ShowAnswerFeedback(quiz);

            var player = NotInitializedException.ThrowIfNull(audioPlayer);
            var audioKey = quiz.Questions[index].AudioResourceKey;
            if (string.IsNullOrEmpty(audioKey))
            {
                player.Stop();
                return;
            }

            var manager = NotInitializedException.ThrowIfNull(resourceManager);
            player.LoadAndPlay(manager.GetResource<AudioClip>(audioKey));
        }

        private void OnAnswerChanged(object? sender, string text)
        {
            var quiz = NotInitializedException.ThrowIfNull(session);
            quiz.SubmitAnswer(text);
            ShowAnswerFeedback(quiz);
        }

        private void ShowAnswerFeedback(QuizSession quiz)
        {
            NotInitializedException.ThrowIfNull(answerFeedback).text = quiz.IsAnswerCorrect ? "Correct!" : string.Empty;
        }

        private void OnDisable()
        {
            tasks.CancelExecution();
            navigation?.Dispose();
            navigation = null;

            if (questionList != null)
            {
                questionList.QuestionSelected -= OnQuestionSelected;
                questionList.Dispose();
                questionList = null;
            }

            if (answerInput != null)
            {
                answerInput.OnTextChanged -= OnAnswerChanged;
                answerInput.Dispose();
                answerInput = null;
            }

            if (audioPlayer != null)
            {
                audioPlayer.Stop();
            }

            session = null;
            answerFeedback = null;
        }

        private void OnDestroy() => tasks.Dispose();
    }
}
