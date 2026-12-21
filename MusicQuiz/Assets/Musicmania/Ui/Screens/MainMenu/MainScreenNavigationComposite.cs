#nullable enable

using System;
using Musicmania.Settings.Ui;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Theming;
using UnityEngine;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Screens.MainMenu
{
    /// <summary>
    /// Displays and themes the quit control.
    /// </summary>
    public sealed class MainScreenNavigationComposite : VisualElement, IDisposable
    {
        private readonly IThemeProvider themeProvider;
        private readonly ButtonControl button;

        public MainScreenNavigationComposite(IThemeProvider themeProvider, VisualElement parent)
        {
            this.themeProvider = themeProvider;
            button = new ButtonControl(themeProvider.CurrentTheme.ButtonStyle) { Text = "Quit" };
            button.OnClick += OnClicked;
            themeProvider.ThemeChanged += OnThemeChanged;
            Add(button);
            parent.Add(this);
        }

        public void Dispose()
        {
            themeProvider.ThemeChanged -= OnThemeChanged;
            button.OnClick -= OnClicked;
            button.Dispose();
        }

        private void OnThemeChanged(object? sender, UITheme theme) => button.SetTheme(theme.ButtonStyle);

        private void OnClicked(object? sender, EventArgs e) => Application.Quit();
    }
}
