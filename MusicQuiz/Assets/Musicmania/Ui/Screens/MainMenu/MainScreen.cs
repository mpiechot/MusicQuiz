#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Musicmania.Exceptions;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Localization;
using Musicmania.Ui.Presenter;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace Musicmania.Ui.Screens.MainMenu
{
    /// <summary>
    ///     Displays the installed packs as album cards, following the UI prototype in Documentations/Musicmania-UI.html.
    /// </summary>
    public sealed class MainScreen : ScreenBase
    {
        private const int PacksPerPage = 3;

        private ResourceManager? resources;
        private IUiText? uiText;
        private QuestionPackListPresenter? packList;
        private IReadOnlyList<QuestionPackSummary> packs = Array.Empty<QuestionPackSummary>();
        private Button creator = null!;
        private Button settings = null!;
        private Button removeSelected = null!;
        private Button previousPackPage = null!;
        private Button nextPackPage = null!;
        private int page;
        private bool initialized;

        /// <summary>
        ///     Raised when the player chooses a pack.
        /// </summary>
        public event Action<QuestionPackSummary>? PackSelected;

        /// <summary>
        ///     Raised after the player confirmed removing packs.
        /// </summary>
        public event Action<IReadOnlyList<Guid>>? RemovePacksRequested;

        /// <summary>
        ///     Raised when the player asks to bring back removed packs.
        /// </summary>
        public event Action? RestorePacksRequested;

        private IUiText UiText => NotInitializedException.ThrowIfNull(uiText);

        /// <summary>
        ///     Sets the localized labels and wires the menu actions.
        /// </summary>
        public void Initialize()
        {
            creator = Root.Q<Button>("creator");
            settings = Root.Q<Button>("settings");
            removeSelected = Root.Q<Button>("removeSelected");
            previousPackPage = Root.Q<Button>("previousPackPage");
            nextPackPage = Root.Q<Button>("nextPackPage");
            creator.clicked += ShowCreatorUnavailable;
            settings.clicked += OpenSettings;
            removeSelected.clicked += ConfirmRemove;
            previousPackPage.clicked += ShowPreviousPackPage;
            nextPackPage.clicked += ShowNextPackPage;
            Root.Q("menuSection").RegisterCallback<PointerDownEvent>(OnBackgroundPointerDown);
            UiText.LanguageChanged += ApplyTexts;
            EnableResponsiveLayout();
            initialized = true;
            ApplyTexts();
            UpdateSelectionBar(Array.Empty<QuestionPackSummary>());
            ShowPackPage(0);
        }

        /// <summary>
        ///     Shows a status message below the pack grid.
        /// </summary>
        /// <param name="message">The localized message; an empty string clears it.</param>
        public void SetStatus(string message) => Root.Q<Label>("menuStatus").text = message;

        /// <summary>
        ///     Replaces the pack cards and unsubscribes the previous cards from their events.
        /// </summary>
        /// <param name="summaries">The current catalog summaries and progress totals.</param>
        public void ShowPacks(IReadOnlyList<QuestionPackSummary> summaries)
        {
            packs = summaries;
            ReleasePacks();
            packList = new QuestionPackListPresenter(NotInitializedException.ThrowIfNull(resources), UiText, summaries);
            packList.Selected += SelectPack;
            packList.SelectionChanged += UpdateSelectionBar;
            Root.Q("packList").Add(packList);
            ShowPackPage(page);
            UpdateSelectionBar(Array.Empty<QuestionPackSummary>());
            UpdatePackCount();
        }

        [Inject]
        private void Construct(ResourceManager resourceManager, IUiText text)
        {
            uiText = text;
            resources = resourceManager;
        }

        private void ApplyTexts()
        {
            SetNavButton(creator, LineIconKind.Edit, UiText.Get(UiTextKeys.NavCreator));
            SetNavButton(settings, LineIconKind.Settings, UiText.Get(UiTextKeys.NavSettings));
            UpdatePackCount();
            if (packList != null)
            {
                ShowPacks(packs);
            }
        }

        private void SetNavButton(Button button, LineIconKind icon, string text)
        {
            button.Clear();
            button.Add(new LineIcon(icon));
            var label = new Label(text);
            label.AddToClassList("nav-label");
            button.Add(label);
            button.tooltip = text;
        }

        private void UpdatePackCount() => Root.Q<Label>("packCount").text = packs.Count == 1
            ? UiText.Get(UiTextKeys.MenuPackCountOne)
            : UiText.Get(UiTextKeys.MenuPackCount, packs.Count);

        private void SelectPack(QuestionPackSummary pack) => PackSelected?.Invoke(pack);

        private void ShowPreviousPackPage() => ShowPackPage(page - 1);

        private void ShowNextPackPage() => ShowPackPage(page + 1);

        private void ShowPackPage(int requestedPage)
        {
            var pages = Math.Max(1, (packs.Count + PacksPerPage - 1) / PacksPerPage);
            page = Mathf.Clamp(requestedPage, 0, pages - 1);
            packList?.ShowPage(page * PacksPerPage, PacksPerPage);
            Root.Q("packPager").style.display = pages > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            Root.Q<Label>("packPage").text = $"{page + 1} / {pages}";
            previousPackPage.SetEnabled(page > 0);
            nextPackPage.SetEnabled(page + 1 < pages);
        }

        private void UpdateSelectionBar(IReadOnlyList<QuestionPackSummary> selected)
        {
            Root.Q("selectionBar").EnableInClassList("visible", selected.Count > 0);
            removeSelected.text = UiText.Get(UiTextKeys.MenuRemoveSelected, selected.Count);
        }

        private void OnBackgroundPointerDown(PointerDownEvent evt)
        {
            // A click outside the cards and the remove button cancels the selection, as on a phone home screen.
            if (packList == null || !packList.Selecting || evt.target is not VisualElement target)
            {
                return;
            }

            for (var element = target; element != null; element = element.parent)
            {
                if (element.ClassListContains("pack-card") || element == removeSelected)
                {
                    return;
                }
            }

            packList.EndSelection();
        }

        private void ConfirmRemove()
        {
            var selected = packList?.SelectedPacks ?? Array.Empty<QuestionPackSummary>();
            if (selected.Count == 0)
            {
                return;
            }

            var ids = selected.Select(pack => pack.Id).ToList();
            ConfirmDialog.Show(
                Root.Q("shell"),
                UiText.Get(UiTextKeys.MenuRemoveConfirm, string.Join(", ", selected.Select(pack => pack.Name))),
                UiText.Get(UiTextKeys.DialogYes),
                UiText.Get(UiTextKeys.DialogNo),
                () =>
                {
                    packList?.EndSelection();
                    RemovePacksRequested?.Invoke(ids);
                });
        }

        private void OpenSettings()
        {
            packList?.EndSelection();
            var panel = new SettingsPresenter(UiText, null, true);
            panel.RestorePacksRequested += () =>
            {
                panel.Close();
                RestorePacksRequested?.Invoke();
            };
            Root.Q("shell").Add(panel);
        }

        private void ShowCreatorUnavailable() => SetStatus(UiText.Get(UiTextKeys.CreatorUnavailable));

        private void ReleasePacks()
        {
            if (packList != null)
            {
                packList.Selected -= SelectPack;
                packList.SelectionChanged -= UpdateSelectionBar;
                packList.Dispose();
                packList = null;
            }
        }

        private void OnDestroy()
        {
            if (initialized)
            {
                creator.clicked -= ShowCreatorUnavailable;
                settings.clicked -= OpenSettings;
                removeSelected.clicked -= ConfirmRemove;
                previousPackPage.clicked -= ShowPreviousPackPage;
                nextPackPage.clicked -= ShowNextPackPage;
                UiText.LanguageChanged -= ApplyTexts;
            }

            ReleasePacks();
        }
    }
}
