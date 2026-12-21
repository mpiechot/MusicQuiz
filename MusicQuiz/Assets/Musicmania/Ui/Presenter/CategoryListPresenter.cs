#nullable enable

using System;
using System.Collections.Generic;
using Musicmania.Data.Categories;
using Musicmania.ResourceManagement;
using Musicmania.Settings.Ui;
using Musicmania.Ui.Theming;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>Renders the available category summaries.</summary>
    internal sealed class CategoryListPresenter : VisualElement, IDisposable
    {
        private readonly IThemeProvider themeProvider;
        private readonly List<CategoryPresenter> presenters = new();

        public CategoryListPresenter(
            IThemeProvider themeProvider,
            ResourceManager resources,
            IEnumerable<CategoryData> categories)
        {
            this.themeProvider = themeProvider;
            foreach (var category in categories)
            {
                var presenter = new CategoryPresenter(category, themeProvider.CurrentTheme, resources);
                presenter.Selected += SelectCategory;
                presenters.Add(presenter);
                Add(presenter);
            }

            themeProvider.ThemeChanged += OnThemeChanged;
        }

        public event Action<CategoryData>? Selected;

        public void Dispose()
        {
            themeProvider.ThemeChanged -= OnThemeChanged;
            foreach (var presenter in presenters)
            {
                presenter.Selected -= SelectCategory;
                presenter.Dispose();
            }

            RemoveFromHierarchy();
        }

        private void SelectCategory(CategoryData category) => Selected?.Invoke(category);

        private void OnThemeChanged(object? sender, UITheme theme)
        {
            foreach (var presenter in presenters)
            {
                presenter.ApplyTheme(theme);
            }
        }
    }
}
