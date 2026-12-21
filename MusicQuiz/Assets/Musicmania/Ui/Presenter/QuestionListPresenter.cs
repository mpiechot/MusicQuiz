#nullable enable

using System;
using System.Collections.Generic;
using Musicmania;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Settings.Ui;
using Musicmania.Ui.Theming;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>
    ///     Presents a list of questions using UI Toolkit.
    /// </summary>
    public sealed class QuestionListPresenter : VisualElement, IDisposable
    {
        private readonly IThemeProvider themeProvider;
        private readonly List<QuestionPresenter> presenters = new();
        private readonly string category;

        /// <summary>
        ///     Initializes a new instance of the <see cref="QuestionListPresenter"/> class.
        /// </summary>
        /// <param name="themeProvider">The theme provider.</param>
        /// <param name="resourceManager">The resource manager.</param>
        /// <param name="audioPlayer">The audio player.</param>
        /// <param name="parent">Parent element to attach to.</param>
        /// <param name="questions">Questions to present.</param>
        /// <param name="categoryName">Current quiz category.</param>
        public QuestionListPresenter(
            IThemeProvider themeProvider,
            ResourceManager resourceManager,
            AudioPlayer audioPlayer,
            VisualElement parent,
            IReadOnlyList<QuestionData> questions,
            string categoryName)
        {
            this.themeProvider = themeProvider ?? throw new ArgumentNullException(nameof(themeProvider));
            _ = parent ?? throw new ArgumentNullException(nameof(parent));
            _ = questions ?? throw new ArgumentNullException(nameof(questions));
            category = categoryName ?? throw new ArgumentNullException(nameof(categoryName));

            style.flexDirection = FlexDirection.Column;
            parent.Add(this);

            themeProvider.ThemeChanged += OnThemeChanged;

            foreach (var question in questions)
            {
                var presenter = new QuestionPresenter(question, category, Theme.ButtonStyle, resourceManager, audioPlayer);
                presenter.OnClicked += OnPresenterClicked;
                Add(presenter);
                presenters.Add(presenter);
            }
        }

        /// <summary>
        ///     Raised when one of the questions is clicked.
        /// </summary>
        public event EventHandler<QuestionPresenter>? QuestionClicked;

        /// <inheritdoc />
        public void Dispose()
        {
            themeProvider.ThemeChanged -= OnThemeChanged;

            foreach (var presenter in presenters)
            {
                presenter.OnClicked -= OnPresenterClicked;
                presenter.Dispose();
            }
        }

        private UITheme Theme => themeProvider.CurrentTheme;

        private void OnThemeChanged(object? sender, UITheme e)
        {
            foreach (var presenter in presenters)
            {
                presenter.SetTheme(e.ButtonStyle);
            }
        }

        private void OnPresenterClicked(object? sender, EventArgs e)
        {
            if (sender is QuestionPresenter presenter)
            {
                QuestionClicked?.Invoke(this, presenter);
            }
        }
    }
}
