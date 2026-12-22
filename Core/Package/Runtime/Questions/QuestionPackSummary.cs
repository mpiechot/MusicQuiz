#nullable enable

using System;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Describes an installed question pack for the catalog menu.
    ///     The catalog supplies the metadata and the current profile's progress counts.
    /// </summary>
    public sealed class QuestionPackSummary
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="QuestionPackSummary"/> class.
        /// </summary>
        /// <param name="id">The stable identifier of the pack.</param>
        /// <param name="name">The name shown in the menu.</param>
        /// <param name="thumbnailResourceKey">The cover resource key, or an empty string when no cover is set.</param>
        /// <param name="version">The installed version of the pack.</param>
        /// <param name="questionCount">The number of questions currently in the pack.</param>
        /// <param name="solvedCount">The number of those questions the current profile has solved.</param>
        /// <param name="description">The short description shown below the name, or an empty string.</param>
        public QuestionPackSummary(Guid id, string name, string thumbnailResourceKey, int version, int questionCount, int solvedCount, string description = "")
        {
            Description = description;
            Id = id;
            Name = name;
            ThumbnailResourceKey = thumbnailResourceKey;
            Version = version;
            QuestionCount = questionCount;
            SolvedCount = solvedCount;
        }

        /// <summary>
        ///     Gets the stable identifier used to open the pack and look up its progress.
        /// </summary>
        public Guid Id { get; }

        /// <summary>
        ///     Gets the pack name shown in the menu.
        /// </summary>
        public string Name { get; }

        /// <summary>
        ///     Gets the cover resource key, or an empty string when the menu should use its fallback.
        /// </summary>
        public string ThumbnailResourceKey { get; }

        /// <summary>
        ///     Gets the installed pack version used to detect changes to the pack.
        /// </summary>
        public int Version { get; }

        /// <summary>
        ///     Gets the number of questions that currently belong to the pack.
        /// </summary>
        public int QuestionCount { get; }

        /// <summary>
        ///     Gets the number of current pack questions solved by the active profile.
        /// </summary>
        public int SolvedCount { get; }

        /// <summary>
        ///     Gets the short description shown below the name, or an empty string.
        /// </summary>
        public string Description { get; }
    }
}
