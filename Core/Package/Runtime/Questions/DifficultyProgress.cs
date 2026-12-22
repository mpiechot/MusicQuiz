#nullable enable

namespace Musicmania.Questions
{
    /// <summary>
    ///     Describes how far the player is in one difficulty of a session.
    /// </summary>
    public readonly struct DifficultyProgress
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="DifficultyProgress"/> struct.
        /// </summary>
        /// <param name="difficulty">The difficulty.</param>
        /// <param name="solved">The number of solved questions of the difficulty.</param>
        /// <param name="total">The number of questions of the difficulty.</param>
        /// <param name="required">The number of solved questions that unlocks the next difficulty.</param>
        public DifficultyProgress(QuestionDifficulty difficulty, int solved, int total, int required)
        {
            Difficulty = difficulty;
            Solved = solved;
            Total = total;
            Required = required;
        }

        /// <summary>
        ///     Gets the difficulty.
        /// </summary>
        public QuestionDifficulty Difficulty { get; }

        /// <summary>
        ///     Gets the number of solved questions of the difficulty.
        /// </summary>
        public int Solved { get; }

        /// <summary>
        ///     Gets the number of questions of the difficulty.
        /// </summary>
        public int Total { get; }

        /// <summary>
        ///     Gets the number of solved questions that unlocks the next difficulty.
        /// </summary>
        public int Required { get; }
    }
}
