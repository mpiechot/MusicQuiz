#nullable enable

using System;
using Musicmania.Settings.Ui;

namespace Musicmania.Ui.Theming
{
    /// <summary>
    ///     Provides the active UI theme and color profile.
    /// </summary>
    public interface IThemeProvider
    {
        /// <summary>
        ///     Occurs after the active theme changes.
        /// </summary>
        event EventHandler<UITheme>? ThemeChanged;

        /// <summary>
        ///     Occurs after the active color profile changes.
        /// </summary>
        event EventHandler<ColorProfile>? ColorProfileChanged;

        /// <summary>
        ///     Gets the active theme.
        /// </summary>
        UITheme CurrentTheme { get; }

        /// <summary>
        ///     Gets the active color profile.
        /// </summary>
        ColorProfile CurrentColorProfile { get; }
    }
}
