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

        public event Action<CategoryData>? Selected;

        public CategoryData Category { get; }

        public void ApplyTheme(UITheme theme) => button.SetTheme(theme.ButtonStyle);

        public void Dispose()
        {
            thumbnail.Dispose();
            button.OnClick -= OnClicked;
            button.Dispose();
        }

        private void OnClicked(object? sender, EventArgs e) => Selected?.Invoke(Category);
    }
}
