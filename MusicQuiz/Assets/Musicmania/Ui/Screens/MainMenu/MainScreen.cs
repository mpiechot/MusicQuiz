#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.Data.Categories;
using Musicmania.Exceptions;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Ui.Presenter;
using Musicmania.Ui.Theming;
using Musicmania.Utils;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace Musicmania.Ui.Screens.MainMenu
{
    /// <summary>
    /// Displays and loads categories for the main menu.
    /// </summary>
    public sealed class MainScreen : ScreenBase
    {
        [SerializeField]
        private UIDocument? document;

        private readonly CancellableTaskCollection tasks = new();
        private IQuizCatalog? catalog;
        private IThemeProvider? themeProvider;
        private ResourceManager? resourceManager;
        private MainScreenNavigationComposite? navigation;
        private CategoryListPresenter? categoryList;

        public event Action<CategoryData>? CategorySelected;

        [Inject]
        public void Construct(IQuizCatalog catalog, IThemeProvider themeProvider, ResourceManager resourceManager)
        {
            this.catalog = catalog;
            this.themeProvider = themeProvider;
            this.resourceManager = resourceManager;
        }

        public override void Show()
        {
            base.Show();
            var root = SerializeFieldNotAssignedException.ThrowIfNull(document).rootVisualElement;
            var theme = NotInitializedException.ThrowIfNull(themeProvider);
            navigation = new MainScreenNavigationComposite(theme, root.Q("mainScreenNavigation"));

            tasks.StartExecution(token => LoadCategoriesAsync(root.Q("categoryList"), token));
        }

        private async UniTask LoadCategoriesAsync(VisualElement parent, CancellationToken cancellationToken)
        {
            var categories = await NotInitializedException.ThrowIfNull(catalog).LoadCategoriesAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            categoryList = new CategoryListPresenter(
                NotInitializedException.ThrowIfNull(themeProvider),
                NotInitializedException.ThrowIfNull(resourceManager),
                parent,
                categories,
                category => CategorySelected?.Invoke(category));
        }

        private void OnDisable()
        {
            tasks.CancelExecution();
            navigation?.Dispose();
            navigation = null;
            categoryList?.Dispose();
            categoryList = null;
        }

        private void OnDestroy() => tasks.Dispose();
    }
}
