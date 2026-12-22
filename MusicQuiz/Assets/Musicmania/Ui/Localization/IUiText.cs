#nullable enable

using System;
using System.Collections.Generic;

namespace Musicmania.Ui.Localization
{
    /// <summary>
    ///     Resolves player-facing interface text and switches the interface language.
    /// </summary>
    public interface IUiText
    {
        /// <summary>
        ///     Occurs after the interface language changed; screens set their texts again.
        /// </summary>
        event Action? LanguageChanged;

        /// <summary>
        ///     Gets the languages the player can choose.
        /// </summary>
        IReadOnlyList<UiLanguage> Languages { get; }

        /// <summary>
        ///     Gets the code of the current interface language, for example <c>de</c>.
        /// </summary>
        string CurrentLanguage { get; }

        /// <summary>
        ///     Gets the localized text for a key and substitutes optional placeholder values.
        /// </summary>
        /// <param name="key">A key from <see cref="UiTextKeys"/>.</param>
        /// <param name="args">The values for the numbered placeholders of the entry.</param>
        /// <returns>The localized text, or the key itself when no entry can be resolved.</returns>
        string Get(string key, params object[] args);

        /// <summary>
        ///     Switches the interface language and remembers the choice for the next start.
        /// </summary>
        /// <param name="code">The code of one of the <see cref="Languages"/>.</param>
        void SetLanguage(string code);
    }
}
