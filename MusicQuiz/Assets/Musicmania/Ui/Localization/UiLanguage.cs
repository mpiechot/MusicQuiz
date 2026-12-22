#nullable enable

namespace Musicmania.Ui.Localization
{
    /// <summary>
    ///     Describes an interface language the player can choose.
    /// </summary>
    public sealed class UiLanguage
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="UiLanguage"/> class.
        /// </summary>
        /// <param name="code">The language code, for example <c>de</c>.</param>
        /// <param name="name">The name of the language in that language, for example <c>Deutsch</c>.</param>
        public UiLanguage(string code, string name)
        {
            Code = code;
            Name = name;
        }

        /// <summary>
        ///     Gets the language code, for example <c>de</c>.
        /// </summary>
        public string Code { get; }

        /// <summary>
        ///     Gets the name of the language in that language.
        /// </summary>
        public string Name { get; }
    }
}
