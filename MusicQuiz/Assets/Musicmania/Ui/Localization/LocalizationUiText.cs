#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Localization;
using UnityEngine;

namespace Musicmania.Ui.Localization
{
    /// <summary>
    ///     Resolves interface text from the <c>UI</c> table of Unity's built-in localization and switches its locale.
    /// </summary>
    /// <remarks>
    ///     The tables load through direct references together with the localization settings, so lookups are
    ///     synchronous once <see cref="LocalizationSettings.InitializeAsync"/> has completed. The chosen locale is kept
    ///     by the <see cref="PlayerPrefLocaleSelector"/> in the startup selectors.
    /// </remarks>
    public sealed class LocalizationUiText : IUiText, IDisposable
    {
        /// <summary>
        ///     The name of the table collection that holds the interface text.
        /// </summary>
        public const string TableName = "UI";

        /// <summary>
        ///     Initializes a new instance of the <see cref="LocalizationUiText"/> class.
        /// </summary>
        public LocalizationUiText()
        {
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        /// <inheritdoc />
        public event Action? LanguageChanged;

        /// <inheritdoc />
        public IReadOnlyList<UiLanguage> Languages =>
            LocalizationSettings.Instance?.AvailableLocales.Where(locale => locale.Enabled)
                .Select(locale => new UiLanguage(locale.Code, locale.LocaleName)).ToList()
            ?? (IReadOnlyList<UiLanguage>)Array.Empty<UiLanguage>();

        /// <inheritdoc />
        public string CurrentLanguage => LocalizationSettings.SelectedLocale?.Code ?? string.Empty;

        /// <inheritdoc />
        public string Get(string key, params object[] args)
        {
            var database = LocalizationSettings.ResourceDatabase;
            var text = database?.GetLocalizedString(TableName, key, args: args.Length == 0 ? null : args);
            if (text != null)
            {
                return text;
            }

            Debug.LogWarning($"Missing localized UI text \"{key}\".");
            return key;
        }

        /// <inheritdoc />
        public void SetLanguage(string code)
        {
            var locale = LocalizationSettings.Instance?.GetLocale(new LocaleIdentifier(code));
            if (locale != null && locale.Code != CurrentLanguage)
            {
                LocalizationSettings.SelectedLocale = locale;
            }
        }

        /// <inheritdoc />
        public void Dispose() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        private void OnLocaleChanged(Locale locale) => LanguageChanged?.Invoke();
    }
}
