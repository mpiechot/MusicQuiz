#nullable enable

using System;
using Musicmania.Settings.Ui;

namespace Musicmania.Ui.Theming
{
    /// <summary>
    ///     Provides the theme and color profile from the app settings for the whole app lifetime.
    /// </summary>
    public class ThemeProvider : IThemeProvider
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="ThemeProvider"/> class.
        /// </summary>
        /// <param name="theme">The theme of the app.</param>
        /// <param name="colorProfile">The color profile of the app.</param>
        public ThemeProvider(UITheme theme, ColorProfile colorProfile)
        {
            CurrentTheme = theme;
            CurrentColorProfile = colorProfile;
            CurrentTheme.EnsureDefaults();
        }

        /// <inheritdoc />
        /// <remarks>
        ///     The theme is fixed for the app lifetime, so this event is never raised.
        /// </remarks>
        public event EventHandler<UITheme>? ThemeChanged
        {
            add { }
            remove { }
        }

        /// <inheritdoc />
        /// <remarks>
        ///     The color profile is fixed for the app lifetime, so this event is never raised.
        /// </remarks>
        public event EventHandler<ColorProfile>? ColorProfileChanged
        {
            add { }
            remove { }
        }

        /// <inheritdoc />
        public UITheme CurrentTheme { get; }

        /// <inheritdoc />
        public ColorProfile CurrentColorProfile { get; }
    }
}
