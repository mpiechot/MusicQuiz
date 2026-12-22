#nullable enable

using System;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Settings.Ui;
using Musicmania.Ui.Controls;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>
    ///     Presents a pack and its artwork.
    /// </summary>
    internal sealed class QuestionPackPresenter : VisualElement, IDisposable
    {
        private readonly ButtonControl button;
        private readonly ResourceImage thumbnail;

        /// <summary>
        ///     Initializes a new instance of the <see cref="QuestionPackPresenter"/> class.
        /// </summary>
        /// <param name="pack">The pack summary to display.</param>
        /// <param name="theme">The current menu theme.</param>
        /// <param name="resources">The resource manager used by the thumbnail.</param>
        public QuestionPackPresenter(QuestionPackSummary pack, UITheme theme, ResourceManager resources)
        {
            Pack = pack;
            AddToClassList("pack-row");

            thumbnail = new ResourceImage(resources, theme.FallbackImage);
            thumbnail.AddToClassList("pack-image");
            thumbnail.ShowImage(pack.ThumbnailResourceKey);
            Add(thumbnail);

            button = new ButtonControl(theme.ButtonStyle) { Text = pack.QuestionCount > 0 ? $"{pack.Name} · {pack.SolvedCount}/{pack.QuestionCount}" : pack.Name };
            button.AddToClassList("pack-button");
            button.OnClick += OnClicked;
            Add(button);
        }

        /// <summary>
        ///     Raised when a player selects the represented pack.
        /// </summary>
        public event Action<QuestionPackSummary>? Selected;

        /// <summary>
        ///     Gets the pack summary displayed by the presenter.
        /// </summary>
        public QuestionPackSummary Pack { get; }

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

        private void OnClicked(object? sender, EventArgs e) => Selected?.Invoke(Pack);
    }
}
