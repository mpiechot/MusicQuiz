#nullable enable

using System;
using System.IO;
using Cysharp.Threading.Tasks;
using Musicmania.Data;
using Musicmania.Exceptions;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Screens;
using Musicmania.Settings;
using Musicmania.Sqlite;
using Musicmania.Ui.Theming;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Musicmania
{
    /// <summary>
    ///     Owns the application lifetime in the AppLoad scene.
    /// </summary>
    public sealed class AppInitializer : LifetimeScope
    {
        private const string LocalProfileId = "local";

        [SerializeField]
        private MusicmaniaSettings? settings;

        [SerializeField]
        private AudioPlayer? audioPlayer;

        /// <inheritdoc />
        protected override void Configure(IContainerBuilder builder)
        {
            var appSettings = SerializeFieldNotAssignedException.ThrowIfNull(settings);
            var player = SerializeFieldNotAssignedException.ThrowIfNull(audioPlayer);

            builder.RegisterComponent(player);
            builder.Register(_ => appSettings.ScreenPrefabCollection, Lifetime.Scoped);
            builder.Register<ResourceManager>(Lifetime.Scoped);
            builder.Register<IThemeProvider>(
                _ => new ThemeProvider(appSettings.UiTheme, appSettings.ColorProfile),
                Lifetime.Scoped);
            builder.Register<ScreenCreator>(Lifetime.Scoped).WithParameter(transform);
            var persistent = Application.persistentDataPath;
            var streaming = Application.streamingAssetsPath;
            var legacy = Path.Combine(persistent, appSettings.ResourceSettings.SaveDataLocation);
            builder.Register(_ => new SqliteQuizStore(Path.Combine(persistent, "musicmania.db"), LocalProfileId), Lifetime.Scoped);
            builder.Register<IQuizProgressStore>(resolver => resolver.Resolve<SqliteQuizStore>(), Lifetime.Scoped);
            builder.Register<IQuizMediaCatalog>(resolver => resolver.Resolve<SqliteQuizStore>(), Lifetime.Scoped);
            builder.Register<IQuizCatalog>(
                resolver => new InstalledQuizCatalog(resolver.Resolve<SqliteQuizStore>(), streaming, persistent, legacy),
                Lifetime.Scoped);
            builder.Register<ScreenManager>(Lifetime.Scoped).WithParameter("profileId", LocalProfileId);
            builder.RegisterEntryPoint<AppStart>(Lifetime.Scoped);
        }

        /// <summary>
        ///     Flushes pending progress when Unity moves the app to the background.
        /// </summary>
        /// <param name="paused">Whether the application is being paused.</param>
        private void OnApplicationPause(bool paused)
        {
            if (paused && Container != null)
            {
                Container.Resolve<ScreenManager>().FlushProgress().Forget();
            }
        }

        /// <summary>
        ///     Attempts a bounded final flush without assuming an abrupt process termination triggers this callback.
        /// </summary>
        private void OnApplicationQuit()
        {
            if (Container == null)
            {
                return;
            }

            try
            {
                Container.Resolve<ScreenManager>().FlushPendingProgressAsync().Wait(TimeSpan.FromMilliseconds(500));
            }
            catch (AggregateException exception)
            {
                Debug.LogWarning(exception.GetBaseException().Message);
            }
        }
    }
}
