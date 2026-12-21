#nullable enable

using System;
using System.IO;
using Cysharp.Threading.Tasks;
using Musicmania.Exceptions;
using Musicmania.Questions;
using Musicmania.Sqlite;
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
            var persistent = Application.persistentDataPath;
            var streaming = Application.streamingAssetsPath;
            var legacy = Path.Combine(persistent, appSettings.ResourceSettings.SaveDataLocation);
            builder.Register(_ => new SqliteQuizStore(Path.Combine(persistent, "musicmania.db")), Lifetime.Scoped);
            builder.Register<IQuizCatalog>(
                resolver => new InstalledQuizCatalog(resolver.Resolve<SqliteQuizStore>(), streaming, persistent, legacy),
                Lifetime.Scoped);
            builder.Register<ScreenManager>(Lifetime.Scoped);
            builder.RegisterEntryPoint<AppStart>(Lifetime.Scoped);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && Container != null)
            {
                Container.Resolve<ScreenManager>().FlushProgress().Forget();
            }
        }

        private void OnApplicationQuit()
        {
            if (Container == null)
            {
                return;
            }

            try
            {
                Container.Resolve<ScreenManager>().PendingProgress.Wait(TimeSpan.FromMilliseconds(500));
            }
            catch (AggregateException exception)
            {
                Debug.LogWarning(exception.GetBaseException().Message);
            }
        }
    }
}
