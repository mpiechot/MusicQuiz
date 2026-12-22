#nullable enable

using Unity.Localization;
using UnityEngine;

namespace Musicmania.Ui.Localization
{
    /// <summary>
    ///     Resolves interface text from the <c>UI</c> table of Unity's built-in localization.
    /// </summary>
    /// <remarks>
    ///     The tables load through direct references together with the localization settings, so lookups are
    ///     synchronous once <see cref="LocalizationSettings.InitializeAsync"/> has completed.
    /// </remarks>
    public sealed class LocalizationUiText : IUiText
    {
        /// <summary>
        ///     The name of the table collection that holds the interface text.
        /// </summary>
        public const string TableName = "UI";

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
    }
}
