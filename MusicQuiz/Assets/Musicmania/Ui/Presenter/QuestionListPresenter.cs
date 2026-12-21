#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Musicmania.Questions;
using Musicmania.Settings.Ui;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Theming;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>
    ///     Virtualizes the numbered question buttons.
    /// </summary>
    internal sealed class QuestionListPresenter : VisualElement, IDisposable
    {
        private readonly IThemeProvider themeProvider;
        private readonly List<QuizQuestion> questions;
        private readonly ListView list;
        private QuizQuestion? selected;

        public QuestionListPresenter(IThemeProvider themeProvider, IEnumerable<QuizQuestion> questions)
        {
            this.themeProvider = themeProvider;
            this.questions = questions.ToList();
            style.flexGrow = 1;

            list = new ListView
            {
                itemsSource = this.questions,
                selectionType = SelectionType.None,
                fixedItemHeight = 48,
                makeItem = MakeButton,
                bindItem = BindButton,
                unbindItem = (element, _) => element.userData = null,
                destroyItem = DestroyButton,
            };
            list.style.flexGrow = 1;
            Add(list);
            themeProvider.ThemeChanged += OnThemeChanged;
        }

        public event Action<QuizQuestion>? Selected;

        public QuizQuestion? FindNext(QuizQuestion question)
        {
            var next = questions.IndexOf(question) + 1;
            return next > 0 && next < questions.Count ? questions[next] : null;
        }

        public void Refresh(QuizQuestion? active)
        {
            selected = active;
            list.RefreshItems();
        }

        public void Dispose()
        {
            themeProvider.ThemeChanged -= OnThemeChanged;
            list.itemsSource = null;
            list.Rebuild();
            RemoveFromHierarchy();
        }

        private VisualElement MakeButton()
        {
            var button = new ButtonControl(themeProvider.CurrentTheme.ButtonStyle);
            button.AddToClassList("question-button");
            button.OnClick += OnClicked;
            return button;
        }

        private void BindButton(VisualElement element, int index)
        {
            var button = (ButtonControl)element;
            var question = questions[index];
            button.userData = question;
            button.Text = $"Frage {question.Number}";
            button.SetTheme(themeProvider.CurrentTheme.ButtonStyle);
            button.EnableInClassList("question-button--selected", question == selected);
            button.EnableInClassList("answer--correct", question.IsSolved);
            button.EnableInClassList("answer--close", !question.IsSolved && question.Result == AnswerResult.Close);
            button.EnableInClassList("answer--incorrect", !question.IsSolved && question.Result == AnswerResult.Incorrect);
        }

        private void DestroyButton(VisualElement element)
        {
            var button = (ButtonControl)element;
            button.OnClick -= OnClicked;
            button.Dispose();
        }

        private void OnClicked(object? sender, EventArgs args)
        {
            if (sender is ButtonControl { userData: QuizQuestion question })
            {
                Selected?.Invoke(question);
            }
        }

        private void OnThemeChanged(object? sender, UITheme theme) => list.RefreshItems();
    }
}
