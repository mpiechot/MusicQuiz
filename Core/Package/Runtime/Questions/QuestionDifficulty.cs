#nullable enable

using System;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Determines the difficulty of a question.
    /// </summary>
    [Serializable]
    public enum QuestionDifficulty
    {
        /// <summary>
        ///     The lowest difficulty group.
        /// </summary>
        VeryEasy,

        /// <summary>
        ///     The easy difficulty group.
        /// </summary>
        Easy,

        /// <summary>
        ///     The intermediate difficulty group.
        /// </summary>
        Medium,

        /// <summary>
        ///     The hard difficulty group.
        /// </summary>
        Hard,

        /// <summary>
        ///     The highest difficulty group.
        /// </summary>
        VeryHard,
    }
}
