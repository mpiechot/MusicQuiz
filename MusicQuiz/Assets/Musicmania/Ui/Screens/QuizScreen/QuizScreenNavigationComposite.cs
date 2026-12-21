#nullable enable

using System;
using Musicmania.Settings.Ui;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Theming;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Screens
{
    /// <summary>
    /// Displays and themes the exit control.
    /// </summary>
    public sealed class QuizScreenNavigationComposite : VisualElement, IDisposable
    {
        private readonly IThemeProvider themeProvider;
        private readonly ButtonControl button;
        private readonly Action exit;

        public QuizScreenNavigationComposite(IThemeProvider themeProvider, VisualElement parent, Action exit)
        {
            this.themeProvider = themeProvider;
            this.exit = exit;
            button = new ButtonControl(themeProvider.CurrentTheme.ButtonStyle) { Text = "Exit" };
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

        private void OnClicked(object? sender, EventArgs e) => exit();
    }
}
