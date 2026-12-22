#nullable enable

using System;
using System.Collections.Generic;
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
        private ResourceManager? resources;
        private IUiText? uiText;
        private QuestionPackListPresenter? packList;
        private Button? quit;
        private Button? addPack;

        /// <summary>
        ///     Raised when the player chooses a pack.
        /// </summary>
        public event Action<QuestionPackSummary>? PackSelected;

        private IUiText UiText => NotInitializedException.ThrowIfNull(uiText);

        /// <summary>
        ///     Sets the localized menu labels and wires the menu actions.
        /// </summary>
        public void Initialize()
        {
            Root.Q<Label>("location").text = UiText.Get(UiTextKeys.MenuLocation);
            Root.Q<Label>("menuTitle").text = UiText.Get(UiTextKeys.MenuTitle);
            Root.Q<Label>("menuSubtitle").text = UiText.Get(UiTextKeys.MenuSubtitle);

            addPack = Root.Q<Button>("addPack");
            addPack.Add(new LineIcon(LineIconKind.Plus));
            addPack.Add(new Label(UiText.Get(UiTextKeys.MenuAddPack)));
            addPack.clicked += ShowAddUnavailable;

            quit = Root.Q<Button>("quit");
            quit.text = UiText.Get(UiTextKeys.MenuQuit);
            quit.clicked += Application.Quit;
        }

        /// <summary>
        ///     Shows a status message below the pack grid.
        /// </summary>
        /// <param name="message">The localized message; an empty string clears it.</param>
        public void SetStatus(string message) => Root.Q<Label>("menuStatus").text = message;

        /// <summary>
        ///     Replaces the pack cards and unsubscribes the previous cards from their events.
        /// </summary>
        /// <param name="packs">The current catalog summaries and progress totals.</param>
        public void ShowPacks(IReadOnlyList<QuestionPackSummary> packs)
        {
            ReleasePacks();
            packList = new QuestionPackListPresenter(NotInitializedException.ThrowIfNull(resources), UiText, packs);
            packList.Selected += SelectPack;
            packList.RemoveRequested += ShowRemoveUnavailable;
            Root.Q("packList").Add(packList);
            Root.Q<Label>("packCount").text = packs.Count == 1
                ? UiText.Get(UiTextKeys.MenuPackCountOne)
                : UiText.Get(UiTextKeys.MenuPackCount, packs.Count);
        }

        [Inject]
        private void Construct(ResourceManager resourceManager, IUiText text)
        {
            uiText = text;
            resources = resourceManager;
        }

        private void SelectPack(QuestionPackSummary pack) => PackSelected?.Invoke(pack);

        // Custom packs and removing packs need the question editor (#27); the prototype's buttons explain that for now.
        private void ShowAddUnavailable() => SetStatus(UiText.Get(UiTextKeys.MenuAddPackUnavailable));

        private void ShowRemoveUnavailable(QuestionPackSummary pack) => SetStatus(UiText.Get(UiTextKeys.MenuRemovePackUnavailable, pack.Name));

        private void ReleasePacks()
        {
            if (packList != null)
            {
                packList.Selected -= SelectPack;
                packList.RemoveRequested -= ShowRemoveUnavailable;
                packList.Dispose();
                packList = null;
            }
        }

        private void OnDestroy()
        {
            if (quit != null)
            {
                quit.clicked -= Application.Quit;
            }

            if (addPack != null)
            {
                addPack.clicked -= ShowAddUnavailable;
            }

            ReleasePacks();
        }
    }
}
