#nullable enable

using Musicmania.Exceptions;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Screens;
using Musicmania.Settings;
using Musicmania.Ui.Theming;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Musicmania
{
    /// <summary>
    /// Configures the services and entry point owned by the startup scene.
    /// </summary>
    public sealed class AppInitializer : LifetimeScope
    {
        [SerializeField]
        private MusicmaniaSettings? settings;

        [SerializeField]
        private AudioPlayer? audioPlayer;

        protected override void Configure(IContainerBuilder builder)
        {
            var appSettings = SerializeFieldNotAssignedException.ThrowIfNull(settings);
            var player = SerializeFieldNotAssignedException.ThrowIfNull(audioPlayer);
            var resourceSettings = appSettings.ResourceSettings;

            builder.RegisterInstance(resourceSettings);
            builder.RegisterInstance(appSettings.ScreenPrefabCollection);
            builder.RegisterInstance(appSettings.UiTheme);
            builder.RegisterInstance(appSettings.ColorProfile);
            builder.RegisterComponent(player);

            builder.Register<ResourceManager>(Lifetime.Scoped);
            builder.Register<ThemeProvider>(Lifetime.Scoped).As<IThemeProvider>();
            builder.Register<StreamingQuizCatalog>(Lifetime.Scoped).As<IQuizCatalog>();
            builder.Register<ScreenCreator>(Lifetime.Scoped).WithParameter(transform);
            builder.RegisterEntryPoint<ScreenManager>(Lifetime.Scoped);
        }
    }
}
