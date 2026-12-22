#nullable enable

namespace Musicmania.Ui.Localization
{
    /// <summary>
    ///     Resolves player-facing interface text for the selected language.
    /// </summary>
    public interface IUiText
    {
        /// <summary>
        ///     Gets the localized text for a key and substitutes optional placeholder values.
        /// </summary>
        /// <param name="key">A key from <see cref="UiTextKeys"/>.</param>
        /// <param name="args">The values for the numbered placeholders of the entry.</param>
        /// <returns>The localized text, or the key itself when no entry can be resolved.</returns>
        string Get(string key, params object[] args);
    }
}
