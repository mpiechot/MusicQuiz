#nullable enable

using System;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Carries a versioned question pack between the bundled catalog, portable manifest and repository.
    /// </summary>
    public sealed class QuestionPack
    {
        /// <summary>
        ///     Gets or sets the stable identity for the same pack across imports.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        ///     Gets or sets the name shown to players.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        ///     Gets or sets the author credited in the package manifest.
        /// </summary>
        public string Author { get; set; } = string.Empty;

        /// <summary>
        ///     Gets or sets the pack description.
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        ///     Gets or sets the cover resource key, or an empty string when no cover is set.
        /// </summary>
        public string Cover { get; set; } = string.Empty;

        /// <summary>
        ///     Gets or sets the pack version used to order updates.
        /// </summary>
        public int Version { get; set; } = 1;

        /// <summary>
        ///     Gets or sets the definitions of the questions assigned to the pack.
        /// </summary>
        public QuestionData[] Questions { get; set; } = Array.Empty<QuestionData>();
    }
}
