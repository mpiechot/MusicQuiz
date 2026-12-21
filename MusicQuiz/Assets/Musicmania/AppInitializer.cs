#nullable enable

using Musicmania.Exceptions;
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
    ///     Configures the application services for the scene.
    /// </summary>
    public sealed class AppInitializer : LifetimeScope
    {
        [SerializeField]
        private MusicmaniaSettings? settings;

        [SerializeField]
        private AudioPlayer? audioPlayer;

        /// <inheritdoc />
        protected override void Configure(IContainerBuilder builder)
        {
            var appSettings = SerializeFieldNotAssignedException.ThrowIfNull(settings, nameof(settings));
            var player = SerializeFieldNotAssignedException.ThrowIfNull(audioPlayer, nameof(audioPlayer));

            builder.RegisterInstance(appSettings.ResourceSettings);
            builder.RegisterComponent(player);
            builder.Register(_ => appSettings.ScreenPrefabCollection, Lifetime.Scoped);

            // The existing resource manager does not implement disposal. Keep its ownership outside VContainer.
            builder.RegisterInstance(new ResourceManager(appSettings.ResourceSettings));
            builder.Register<IThemeProvider>(
                _ => new ThemeProvider(appSettings.UiTheme, appSettings.ColorProfile),
                Lifetime.Scoped);

            builder.Register<ScreenCreator>(Lifetime.Scoped);
            builder.Register<ScreenManager>(Lifetime.Scoped);
            builder.RegisterBuildCallback(resolver => resolver.Resolve<ScreenManager>().ShowMainScreen());
        }
    }
}
