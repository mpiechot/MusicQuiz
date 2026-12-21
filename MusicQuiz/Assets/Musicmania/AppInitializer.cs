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
    /// <summary>Owns the application lifetime in the AppLoad scene.</summary>
    public sealed class AppInitializer : LifetimeScope
    {
        [SerializeField]
        private MusicmaniaSettings? settings;

        [SerializeField]
        private AudioPlayer? audioPlayer;

        /// <inheritdoc />
        protected override void Configure(IContainerBuilder builder)
        {
            var appSettings = SerializeFieldNotAssignedException.ThrowIfNull(settings);
            var player = SerializeFieldNotAssignedException.ThrowIfNull(audioPlayer);

            builder.RegisterInstance(appSettings.ResourceSettings);
            builder.RegisterComponent(player);
            builder.Register(_ => appSettings.ScreenPrefabCollection, Lifetime.Scoped);
            builder.Register<ResourceManager>(Lifetime.Scoped);
            builder.Register<IThemeProvider>(
                _ => new ThemeProvider(appSettings.UiTheme, appSettings.ColorProfile),
                Lifetime.Scoped);
            builder.Register<ScreenCreator>(Lifetime.Scoped).WithParameter(transform);
            builder.Register<ScreenManager>(Lifetime.Scoped);
            builder.RegisterEntryPoint<AppStart>(Lifetime.Scoped);
        }
    }
}
