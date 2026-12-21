#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Represents a DTO for question data.
    /// </summary>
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
        public QuestionData(string solution, string audioResourceKey, QuestionDifficulty difficulty, bool askForExactName)
        {
            Solution = solution;
            AudioResourceKey = audioResourceKey;
            Difficulty = difficulty;
            AskForExactName = askForExactName;
        }

        /// <summary>
        ///     Gets the expected answer for the question.
        /// </summary>
        [JsonProperty("name")]
        public string Solution { get; private set; } = string.Empty;

        /// <summary>
        ///     Gets or sets the image resource key.
        ///     This is used to load the resource via the Unity resource manager
        /// </summary>
        [JsonProperty("imageResourceKey")]
        public string ImageResourceKey { get; private set; } = string.Empty;

        /// <summary>
        ///     Gets or sets a value indicating whether the user is asked for the exakt name or just the overall series name.
        /// </summary>
        [JsonProperty("exact")]
        public bool AskForExactName { get; private set; }

        /// <summary>
        ///     Gets or sets the audio resource key.
        ///     This is used to load the resource via the Unity resource manager
        /// </summary>
        [JsonProperty("audioResourceKey")]
        public string AudioResourceKey { get; private set; } = string.Empty;

        /// <summary>
        ///     Gets the list of available tipps for the question.
        /// </summary>
        [JsonProperty("tipps")]
        public List<string> Tipps { get; } = new();

        /// <summary>
        ///     Gets or sets the difficulty level of the question.
        /// </summary>
        [JsonProperty("difficulty")]
        public QuestionDifficulty Difficulty { get; private set; }

        /// <summary>
        ///     Gets or sets the list of savestates for this question.
        /// </summary>
        [JsonProperty("questionSaves")]
        public List<QuestionSaveData> QuestionSaves { get; } = new();
    }
}
