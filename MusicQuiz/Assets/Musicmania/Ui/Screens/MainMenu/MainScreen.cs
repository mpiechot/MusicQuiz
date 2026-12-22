#nullable enable

using System;
using System.Collections.Generic;
using Musicmania.Exceptions;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Ui.Presenter;
using Musicmania.Ui.Theming;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace Musicmania.Ui.Screens.MainMenu
{
    /// <summary>
    ///     Displays the available quiz packs.
    /// </summary>
    public sealed class MainScreen : ScreenBase
    {
        private ResourceManager? resources;
        private IThemeProvider? theme;
        private QuestionPackListPresenter? packList;
        private Button? quit;

        /// <summary>
        ///     Raised when the player chooses a pack.
        /// </summary>
        public event Action<QuestionPackSummary>? PackSelected;

        internal void Initialize()
        {
            quit = Root.Q<Button>("quit");
            quit.clicked += Application.Quit;
        }

        internal void SetStatus(string message) => Root.Q<Label>("menuStatus").text = message;

        /// <summary>
        ///     Replaces the pack list and unsubscribes previous rows from selection events.
        /// </summary>
        /// <param name="packs">The current catalog summaries and progress totals.</param>
        internal void ShowPacks(IReadOnlyList<QuestionPackSummary> packs)
        {
            ReleasePacks();
            var provider = NotInitializedException.ThrowIfNull(theme);
            var manager = NotInitializedException.ThrowIfNull(resources);
            packList = new QuestionPackListPresenter(provider, manager, packs);
            packList.Selected += SelectPack;
            Root.Q<ScrollView>("packList").Add(packList);
        }

        [Inject]
        private void Construct(ResourceManager resourceManager, IThemeProvider themeProvider)
        {
            resources = resourceManager;
            theme = themeProvider;
        }

        private void SelectPack(QuestionPackSummary pack) => PackSelected?.Invoke(pack);

        private void ReleasePacks()
        {
            if (packList != null)
            {
                packList.Selected -= SelectPack;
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

            ReleasePacks();
        }
    }
}
