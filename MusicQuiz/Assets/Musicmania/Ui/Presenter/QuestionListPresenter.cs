#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Musicmania.Questions;
using Musicmania.Settings.Ui;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Localization;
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
        private readonly IUiText uiText;
        private readonly List<QuizQuestion> questions;
        private readonly ListView list;
        private QuizQuestion? selected;

        /// <summary>
        ///     Initializes a new instance of the <see cref="QuestionListPresenter"/> class.
        /// </summary>
        /// <param name="themeProvider">The source of the current UI theme.</param>
        /// <param name="uiText">The source of the localized row labels.</param>
        /// <param name="questions">The questions in their persistent session order.</param>
        public QuestionListPresenter(IThemeProvider themeProvider, IUiText uiText, IEnumerable<QuizQuestion> questions)
        {
            this.themeProvider = themeProvider;
            this.uiText = uiText;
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

        /// <summary>
        ///     Raised when the player selects a bound question row.
        /// </summary>
        public event Action<QuizQuestion>? Selected;

        /// <summary>
        ///     Finds a candidate for optional prefetch without changing the selected question.
        /// </summary>
        /// <param name="question">The currently selected question.</param>
        /// <returns>The next question in session order, or null if none exists.</returns>
        public QuizQuestion? FindNext(QuizQuestion question)
        {
            var next = questions.IndexOf(question) + 1;
            return next > 0 && next < questions.Count ? questions[next] : null;
        }

        /// <summary>
        ///     Rebinds the visible rows to reflect the selected question and latest domain state.
        /// </summary>
        /// <param name="active">The current question, or null before a selection.</param>
        public void Refresh(QuizQuestion? active)
        {
            selected = active;
            list.RefreshItems();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            themeProvider.ThemeChanged -= OnThemeChanged;
            list.itemsSource = null;
            list.Rebuild();
            RemoveFromHierarchy();
        }

        /// <summary>
        ///     Creates a reusable virtualized row and subscribes once to its click event.
        /// </summary>
        /// <returns>The reusable row element.</returns>
        private VisualElement MakeButton()
        {
            var button = new ButtonControl(themeProvider.CurrentTheme.ButtonStyle);
            button.AddToClassList("question-button");
            button.OnClick += OnClicked;
            return button;
        }

        /// <summary>
        ///     Rebinds a recycled row to a question and restores all selection and result styling.
        /// </summary>
        /// <param name="element">The recycled button.</param>
        /// <param name="index">The index in the ordered session questions.</param>
        private void BindButton(VisualElement element, int index)
        {
            var button = (ButtonControl)element;
            var question = questions[index];
            button.userData = question;
            button.Text = uiText.Get(UiTextKeys.QuizQuestionNumber, question.Number);
            button.SetTheme(themeProvider.CurrentTheme.ButtonStyle);
            button.EnableInClassList("question-button--selected", question == selected);
            button.EnableInClassList("answer--correct", question.IsSolved);
            button.EnableInClassList("answer--close", !question.IsSolved && question.Result == AnswerResult.Close);
            button.EnableInClassList("answer--incorrect", !question.IsSolved && question.Result == AnswerResult.Incorrect);
        }

        /// <summary>
        ///     Releases a row that virtualization no longer needs.
        /// </summary>
        /// <param name="element">The row to destroy.</param>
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
