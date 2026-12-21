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
    /// <summary>
    ///     Presents a list of available categories using UI Toolkit.
    /// </summary>
    public sealed class CategoryListPresenter : VisualElement, IDisposable
    {
        private readonly IThemeProvider themeProvider;

        private readonly List<CategoryPresenter> categoryPresenters = new();

        /// <summary>
        ///     Initializes a new instance of the <see cref="CategoryListPresenter"/> class.
        /// </summary>
        /// <param name="themeProvider">The theme provider.</param>
        /// <param name="resourceManager">The thumbnail resource manager.</param>
        /// <param name="parent">The parent element to attach to.</param>
        /// <param name="categories">The categories to present.</param>
        /// <param name="selectCategory">The category selection callback.</param>
        /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
        public CategoryListPresenter(
            IThemeProvider themeProvider,
            ResourceManager resourceManager,
            VisualElement parent,
            CategoriesCollectionData categories,
            Action<CategoryData> selectCategory)
        {
            this.themeProvider = themeProvider ?? throw new ArgumentNullException(nameof(themeProvider));
            _ = parent ?? throw new ArgumentNullException(nameof(parent));
            _ = categories ?? throw new ArgumentNullException(nameof(categories));

            style.flexDirection = FlexDirection.Column;
            parent.Add(this);

            themeProvider.ThemeChanged += OnThemeChanged;

            foreach (var category in categories.Categories)
            {
                var presenter = new CategoryPresenter(category, Theme.ButtonStyle, resourceManager, selectCategory);
                Add(presenter);
                categoryPresenters.Add(presenter);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            themeProvider.ThemeChanged -= OnThemeChanged;

            foreach (var presenter in categoryPresenters)
            {
                presenter.Dispose();
            }
        }

        private UITheme Theme => themeProvider.CurrentTheme;

        private void OnThemeChanged(object? sender, UITheme e)
        {
            foreach (var presenter in categoryPresenters)
            {
                presenter.SetTheme(e.ButtonStyle);
            }
        }
    }
}

