#nullable enable

using System;
using System.Collections.Generic;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Ui.Localization;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>
    ///     Arranges the pack cards in the grid of the main menu.
    /// </summary>
    public sealed class QuestionPackListPresenter : VisualElement, IDisposable
    {
        private readonly List<QuestionPackPresenter> presenters = new();

        /// <summary>
        ///     Initializes a new instance of the <see cref="QuestionPackListPresenter"/> class.
        /// </summary>
        /// <param name="resources">The resource manager that loads the pack covers.</param>
        /// <param name="uiText">The source of the localized labels.</param>
        /// <param name="packs">The installed packs in menu order.</param>
        public QuestionPackListPresenter(ResourceManager resources, IUiText uiText, IEnumerable<QuestionPackSummary> packs)
        {
            AddToClassList("pack-grid");
            foreach (var pack in packs)
            {
                var presenter = new QuestionPackPresenter(pack, resources, uiText);
                presenter.Selected += SelectPack;
                presenter.RemoveRequested += RequestRemove;
                presenters.Add(presenter);
                Add(presenter);
            }
        }

        /// <summary>
        ///     Raised when the player opens a pack.
        /// </summary>
        public event Action<QuestionPackSummary>? Selected;

        /// <summary>
        ///     Raised when the player asks to remove a pack.
        /// </summary>
        public event Action<QuestionPackSummary>? RemoveRequested;

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var presenter in presenters)
            {
                presenter.Selected -= SelectPack;
                presenter.RemoveRequested -= RequestRemove;
                presenter.Dispose();
            }

            presenters.Clear();
            RemoveFromHierarchy();
        }

        private void SelectPack(QuestionPackSummary pack) => Selected?.Invoke(pack);

        private void RequestRemove(QuestionPackSummary pack) => RemoveRequested?.Invoke(pack);
    }
}
