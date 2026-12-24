#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Ui.Localization;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>
    ///     Arranges the pack cards and runs the selection mode for removing packs.
    /// </summary>
    /// <remarks>
    ///     A long press on a card starts the selection mode with that card selected. While it is active, a click
    ///     toggles a card instead of opening it, and <see cref="EndSelection"/> or an empty selection leaves the mode.
    /// </remarks>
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
                presenter.Clicked += OnClicked;
                presenter.LongPressed += OnLongPressed;
                presenters.Add(presenter);
                Add(presenter);
            }
        }

        /// <summary>
        ///     Raised when the player opens a pack.
        /// </summary>
        public event Action<QuestionPackSummary>? Selected;

        /// <summary>
        ///     Raised when the selection for removal changes; the list holds the selected packs.
        /// </summary>
        public event Action<IReadOnlyList<QuestionPackSummary>>? SelectionChanged;

        /// <summary>
        ///     Gets a value indicating whether the selection mode is active.
        /// </summary>
        public bool Selecting { get; private set; }

        /// <summary>
        ///     Gets the packs selected for removal.
        /// </summary>
        public IReadOnlyList<QuestionPackSummary> SelectedPacks => presenters.Where(card => card.Selected).Select(card => card.Pack).ToList();

        /// <summary>
        ///     Displays a page of cards while retaining selections across pages.
        /// </summary>
        /// <param name="first">The index of the first card to display.</param>
        /// <param name="count">The maximum number of cards on the page.</param>
        public void ShowPage(int first, int count)
        {
            for (var index = 0; index < presenters.Count; index++)
            {
                presenters[index].style.display = index >= first && index - first < count ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>
        ///     Leaves the selection mode and clears the selection.
        /// </summary>
        public void EndSelection()
        {
            if (!Selecting)
            {
                return;
            }

            Selecting = false;
            foreach (var card in presenters)
            {
                card.Selected = false;
                card.SetWiggling(false);
            }

            SelectionChanged?.Invoke(SelectedPacks);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var presenter in presenters)
            {
                presenter.Clicked -= OnClicked;
                presenter.LongPressed -= OnLongPressed;
                presenter.Dispose();
            }

            presenters.Clear();
            RemoveFromHierarchy();
        }

        private void OnClicked(QuestionPackPresenter card)
        {
            if (!Selecting)
            {
                Selected?.Invoke(card.Pack);
                return;
            }

            card.Selected = !card.Selected;
            card.SetWiggling(card.Selected);
            if (presenters.All(other => !other.Selected))
            {
                EndSelection();
                return;
            }

            SelectionChanged?.Invoke(SelectedPacks);
        }

        private void OnLongPressed(QuestionPackPresenter card)
        {
            Selecting = true;
            card.Selected = true;
            card.SetWiggling(true);
            SelectionChanged?.Invoke(SelectedPacks);
        }
    }
}
