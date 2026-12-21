#nullable enable

using System;
using System.Collections.Generic;
using Musicmania.Data.Categories;
using Musicmania.Exceptions;
using Musicmania.ResourceManagement;
using Musicmania.Ui.Presenter;
using Musicmania.Ui.Theming;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace Musicmania.Ui.Screens.MainMenu
{
    /// <summary>Displays the available quiz categories.</summary>
    public sealed class MainScreen : ScreenBase
    {
        private ResourceManager? resources;
        private IThemeProvider? theme;
        private CategoryListPresenter? categoryList;
        private Button? quit;

        /// <summary>Raised when the player chooses a category.</summary>
        public event Action<CategoryData>? CategorySelected;

        internal void Initialize()
        {
            quit = Root.Q<Button>("quit");
            quit.clicked += Application.Quit;
        }

        internal void SetStatus(string message) => Root.Q<Label>("menuStatus").text = message;

        internal void ShowCategories(IReadOnlyList<CategoryData> categories)
        {
            ReleaseCategories();
            var provider = NotInitializedException.ThrowIfNull(theme);
            var manager = NotInitializedException.ThrowIfNull(resources);
            categoryList = new CategoryListPresenter(provider, manager, categories);
            categoryList.Selected += SelectCategory;
            Root.Q<ScrollView>("categoryList").Add(categoryList);
        }

        [Inject]
        private void Construct(ResourceManager resourceManager, IThemeProvider themeProvider)
        {
            resources = resourceManager;
            theme = themeProvider;
        }

        private void SelectCategory(CategoryData category) => CategorySelected?.Invoke(category);

        private void ReleaseCategories()
        {
            if (categoryList != null)
            {
                categoryList.Selected -= SelectCategory;
                categoryList.Dispose();
                categoryList = null;
            }
        }

        private void OnDestroy()
        {
            if (quit != null)
            {
                quit.clicked -= Application.Quit;
            }

            ReleaseCategories();
        }
    }
}
