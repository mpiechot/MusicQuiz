#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.Data.Categories;
using Musicmania.Exceptions;
using Musicmania.ResourceManagement;
using Musicmania.Settings;
using Musicmania.Ui.Presenter;
using Musicmania.Ui.Theming;
using Musicmania.Utils;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace Musicmania.Ui.Screens.MainMenu
{
    /// <summary>
    ///     Main menu screen implemented using UI Toolkit.
    /// </summary>
    public class MainScreen : ScreenBase
    {
        [SerializeField]
        private UIDocument? document;

        private ResourceManager? resourceManager;
        private ResourceSettings? resourceSettings;
        private ScreenManager? screenManager;
        private IThemeProvider? themeProvider;
        private MainScreenNavigationComposite? navigation;
        private CategoryListPresenter? categoryListPresenter;
        private readonly CancellableTaskCollection taskCollection = new();

        private UIDocument Document => SerializeFieldNotAssignedException.ThrowIfNull(document);

        private MainScreenNavigationComposite Navigation => NotInitializedException.ThrowIfNull(navigation);

        [Inject]
        private void Construct(
            ResourceManager resourceManager,
            ResourceSettings resourceSettings,
            ScreenManager screenManager,
            IThemeProvider themeProvider)
        {
            this.resourceManager = resourceManager;
            this.resourceSettings = resourceSettings;
            this.screenManager = screenManager;
            this.themeProvider = themeProvider;
        }

        /// <summary>
        ///     Initializes the main screen after the prefab's UI document is active.
        /// </summary>
        internal void Initialize()
        {
            var root = Document.rootVisualElement;
            var navigationRoot = root.Q("mainScreenNavigation") ?? throw new InvalidOperationException("mainScreenNavigation element not found");
            navigation = new MainScreenNavigationComposite(NotInitializedException.ThrowIfNull(themeProvider), navigationRoot);

            taskCollection.StartExecution(InitializeCategoriesAsync);
        }

        /// <summary>
        ///     Shows the main menu screen.
        /// </summary>
        public override void Show()
        {
            base.Show();
            Navigation.Show();
        }

        /// <summary>
        ///     Hides the main menu screen.
        /// </summary>
        public override void Hide()
        {
            Navigation.Hide();
            base.Hide();
        }

        /// <summary>
        ///     Cleans up resources on destruction.
        /// </summary>
        private void OnDestroy()
        {
            navigation?.Dispose();
            categoryListPresenter?.Dispose();
            taskCollection.Dispose();
        }

        /// <summary>
        ///     Loads categories and creates the corresponding UI elements.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token for async operations.</param>
        private async UniTask InitializeCategoriesAsync(CancellationToken cancellationToken)
        {
            var resources = NotInitializedException.ThrowIfNull(resourceManager);
            var settings = NotInitializedException.ThrowIfNull(resourceSettings);
            var categoriesResource = resources.GetResource<CategoriesCollectionData>(settings.CategoriesFileLocation);
            var categories = await categoriesResource.LoadAsync(cancellationToken);
            var root = Document.rootVisualElement;
            var listRoot = root.Q("categoryList") ?? root;
            categoryListPresenter = new CategoryListPresenter(
                NotInitializedException.ThrowIfNull(themeProvider),
                resources,
                NotInitializedException.ThrowIfNull(screenManager),
                listRoot,
                categories);
        }
    }
}
