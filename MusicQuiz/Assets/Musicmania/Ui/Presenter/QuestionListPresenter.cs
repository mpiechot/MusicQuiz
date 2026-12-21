#nullable enable

using System;
using System.Collections.Generic;
using Musicmania.Questions;
using Musicmania.Settings.Ui;
using Musicmania.Ui.Theming;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>Displays the numbered questions and their answer status.</summary>
    internal sealed class QuestionListPresenter : VisualElement, IDisposable
    {
        private readonly IThemeProvider themeProvider;
        private readonly List<QuestionPresenter> presenters = new();

        public QuestionListPresenter(IThemeProvider themeProvider, IEnumerable<QuizQuestion> questions)
        {
            this.themeProvider = themeProvider;
            foreach (var question in questions)
            {
                var presenter = new QuestionPresenter(question, themeProvider.CurrentTheme.ButtonStyle);
                presenter.Selected += SelectQuestion;
                presenters.Add(presenter);
                Add(presenter.Button);
            }

            themeProvider.ThemeChanged += OnThemeChanged;
        }

        public event Action<QuizQuestion>? Selected;

        public void Refresh(QuizQuestion? selected)
        {
            foreach (var presenter in presenters)
            {
                presenter.Refresh(presenter.Question == selected);
            }
        }

        public void Dispose()
        {
            themeProvider.ThemeChanged -= OnThemeChanged;
            foreach (var presenter in presenters)
            {
                presenter.Selected -= SelectQuestion;
                presenter.Dispose();
            }

            RemoveFromHierarchy();
        }

        private void SelectQuestion(QuizQuestion question) => Selected?.Invoke(question);

        private void OnThemeChanged(object? sender, UITheme theme)
        {
            foreach (var presenter in presenters)
            {
                presenter.Button.SetTheme(theme.ButtonStyle);
            }
        }
    }
}
