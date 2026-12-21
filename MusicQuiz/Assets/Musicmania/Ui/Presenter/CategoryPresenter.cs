#nullable enable

using System;
using Musicmania.Data.Categories;
using Musicmania.ResourceManagement;
using Musicmania.Settings.Ui;
using Musicmania.Ui.Controls;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>Presents a category and its artwork.</summary>
    internal sealed class CategoryPresenter : VisualElement, IDisposable
    {
        private readonly ButtonControl button;
        private readonly ResourceImage thumbnail;

        /// <summary>
        ///     Initializes a new instance of the <see cref="CategoryPresenter"/> class.
        /// </summary>
        /// <param name="category">The pack summary to display.</param>
        /// <param name="theme">The current menu theme.</param>
        /// <param name="resources">The resource manager used by the thumbnail.</param>
        public CategoryPresenter(CategoryData category, UITheme theme, ResourceManager resources)
        {
            Category = category;
            AddToClassList("category-row");

            thumbnail = new ResourceImage(resources, theme.FallbackImage);
            thumbnail.AddToClassList("category-image");
            thumbnail.ShowImage(category.ThumbnailResourceKey);
            Add(thumbnail);

            button = new ButtonControl(theme.ButtonStyle) { Text = category.QuestionCount > 0 ? $"{category.Name} · {category.SolvedCount}/{category.QuestionCount}" : category.Name };
            button.AddToClassList("category-button");
            button.OnClick += OnClicked;
            Add(button);
        }

        /// <summary>
        ///     Raised when a player selects the represented pack.
        /// </summary>
        public event Action<CategoryData>? Selected;

        /// <summary>
        ///     Gets the pack summary displayed by the presenter.
        /// </summary>
        public CategoryData Category { get; }

        /// <summary>
        ///     Updates the button using the supplied theme.
        /// </summary>
        /// <param name="theme">The theme to apply.</param>
        public void ApplyTheme(UITheme theme) => button.SetTheme(theme.ButtonStyle);

        /// <inheritdoc />
        public void Dispose()
        {
            thumbnail.Dispose();
            button.OnClick -= OnClicked;
            button.Dispose();
        }

        private void OnClicked(object? sender, EventArgs e) => Selected?.Invoke(Category);
    }
}
