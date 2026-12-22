#nullable enable

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Represents a DTO for question data.
    /// </summary>
    /// <remarks>
    ///     The JSON names are shared by the bundled catalog and portable question packs.
    ///     The SQLite store maps its rows directly to the constructor.
    /// </remarks>
    public class QuestionData
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="QuestionData"/> class for deserialization.
        /// </summary>
        public QuestionData()
        {
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="QuestionData"/> class from catalog data.
        /// </summary>
        /// <param name="solution">The expected answer.</param>
        /// <param name="audioResourceKey">The clip resource key.</param>
        /// <param name="difficulty">The difficulty group.</param>
        /// <param name="askForExactName">Whether to ask for a title instead of a series.</param>
        /// <param name="id">A durable ID supplied by the catalog.</param>
        /// <param name="revision">The compatible revision of this question.</param>
        /// <param name="imageResourceKey">The optional artwork key.</param>
        public QuestionData(string solution, string audioResourceKey, QuestionDifficulty difficulty, bool askForExactName, Guid id = default, int revision = 1, string imageResourceKey = "")
        {
            Id = id;
            Revision = revision;
            ImageResourceKey = imageResourceKey;
            Solution = solution;
            AudioResourceKey = audioResourceKey;
            Difficulty = difficulty;
            AskForExactName = askForExactName;
        }

        /// <summary>
        ///     Gets the catalog's durable question identifier.
        /// </summary>
        [JsonProperty("id")]
        public Guid Id { get; private set; }

        /// <summary>
        ///     Gets the compatible content revision.
        /// </summary>
        [JsonProperty("revision")]
        public int Revision { get; private set; } = 1;

        /// <summary>
        ///     Gets the expected answer for the question.
        /// </summary>
        [JsonProperty("name")]
        public string Solution { get; private set; } = string.Empty;

        /// <summary>
        ///     Gets the resource key for the image displayed after the question is solved.
        /// </summary>
        [JsonProperty("imageResourceKey")]
        public string ImageResourceKey { get; private set; } = string.Empty;

        /// <summary>
        ///     Gets a value indicating whether the answer must name the exact title instead of its series.
        /// </summary>
        [JsonProperty("exact")]
        public bool AskForExactName { get; private set; }

        /// <summary>
        ///     Gets the resource key for the question's audio clip.
        /// </summary>
        [JsonProperty("audioResourceKey")]
        public string AudioResourceKey { get; private set; } = string.Empty;

        /// <summary>
        ///     Gets the hints in the order they may be revealed.
        /// </summary>
        [JsonProperty("tipps")]
        public List<string> Tipps { get; } = new();

        /// <summary>
        ///     Gets the difficulty level used when assigning question positions.
        /// </summary>
        [JsonProperty("difficulty")]
        public QuestionDifficulty Difficulty { get; private set; }
    }
}
