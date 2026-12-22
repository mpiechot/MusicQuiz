#nullable enable

using System;
using System.Collections.Generic;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Settings.Ui;
using Musicmania.Ui.Theming;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>
    ///     Renders the available pack summaries.
    /// </summary>
    internal sealed class QuestionPackListPresenter : VisualElement, IDisposable
    {
        private readonly IThemeProvider themeProvider;
        private readonly List<QuestionPackPresenter> presenters = new();

        public QuestionPackListPresenter(
            IThemeProvider themeProvider,
            ResourceManager resources,
            IEnumerable<QuestionPackSummary> packs)
        {
            this.themeProvider = themeProvider;
            foreach (var pack in packs)
            {
                var presenter = new QuestionPackPresenter(pack, themeProvider.CurrentTheme, resources);
                presenter.Selected += SelectPack;
                presenters.Add(presenter);
                Add(presenter);
            }

            themeProvider.ThemeChanged += OnThemeChanged;
        }

        public event Action<QuestionPackSummary>? Selected;

        public void Dispose()
        {
            themeProvider.ThemeChanged -= OnThemeChanged;
            foreach (var presenter in presenters)
            {
                presenter.Selected -= SelectPack;
                presenter.Dispose();
            }

            RemoveFromHierarchy();
        }

        private void SelectPack(QuestionPackSummary pack) => Selected?.Invoke(pack);

        private void OnThemeChanged(object? sender, UITheme theme)
        {
            foreach (var presenter in presenters)
            {
                presenter.ApplyTheme(theme);
            }
        }
    }
}
