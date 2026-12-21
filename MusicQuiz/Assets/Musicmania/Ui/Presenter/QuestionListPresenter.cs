#nullable enable

using System;
using System.Collections.Generic;
using Musicmania.Questions;
using Musicmania.Settings.Ui;
using Musicmania.Ui.Theming;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>
    /// Displays the question buttons and reports the selected index.
    /// </summary>
    public sealed class QuestionListPresenter : VisualElement, IDisposable
    {
        private readonly IThemeProvider themeProvider;
        private readonly List<QuestionPresenter> presenters = new();

        public QuestionListPresenter(IThemeProvider themeProvider, VisualElement parent, IReadOnlyList<QuestionData> questions)
        {
            this.themeProvider = themeProvider;
            style.flexDirection = FlexDirection.Column;

            for (var index = 0; index < questions.Count; index++)
            {
                var presenter = new QuestionPresenter(index, themeProvider.CurrentTheme.ButtonStyle);
                presenter.Selected += SelectQuestion;
                Add(presenter);
                presenters.Add(presenter);
            }

            parent.Add(this);
            themeProvider.ThemeChanged += OnThemeChanged;
        }

        public event Action<int>? QuestionSelected;

        public void Dispose()
        {
            themeProvider.ThemeChanged -= OnThemeChanged;

            foreach (var presenter in presenters)
            {
                presenter.Selected -= SelectQuestion;
                presenter.Dispose();
            }
        }

        private void SelectQuestion(int index) => QuestionSelected?.Invoke(index);

        private void OnThemeChanged(object? sender, UITheme theme)
        {
            foreach (var presenter in presenters)
            {
                presenter.SetTheme(theme.ButtonStyle);
            }
        }
    }
}
