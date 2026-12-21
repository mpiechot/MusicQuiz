#nullable enable

using System;
using Musicmania.Questions;
using Musicmania.Settings.Ui;
using Musicmania.Ui.Controls;

namespace Musicmania.Ui.Presenter
{
    /// <summary>Presents a numbered question without revealing its solution.</summary>
    internal sealed class QuestionPresenter : IDisposable
    {
        public QuestionPresenter(QuizQuestion question, ButtonStyle style)
        {
            Question = question;
            Button = new ButtonControl(style) { Text = $"Frage {question.Number}" };
            Button.AddToClassList("question-button");
            Button.OnClick += OnClicked;
            Refresh(false);
        }

        public event Action<QuizQuestion>? Selected;

        public QuizQuestion Question { get; }

        public ButtonControl Button { get; }

        public void Refresh(bool selected)
        {
            Button.EnableInClassList("question-button--selected", selected);
            Button.EnableInClassList("answer--correct", Question.Result == AnswerResult.Correct);
            Button.EnableInClassList("answer--close", Question.Result == AnswerResult.Close);
            Button.EnableInClassList("answer--incorrect", Question.Result == AnswerResult.Incorrect);
        }

        public void Dispose()
        {
            Button.OnClick -= OnClicked;
            Button.Dispose();
        }

        private void OnClicked(object? sender, EventArgs e) => Selected?.Invoke(Question);
    }
}
