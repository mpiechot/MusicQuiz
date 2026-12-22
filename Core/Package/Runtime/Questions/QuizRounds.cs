#nullable enable

using System;
using System.Collections.Generic;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Splits a session into rounds of five questions and decides which rounds are unlocked.
    /// </summary>
    /// <remarks>
    ///     A round is unlocked when every earlier round has at least <see cref="RequiredCorrect"/> solved
    ///     questions, or all of its questions solved when it has fewer. The first round is always unlocked.
    ///     Rounds follow the session order, so they start with the easiest questions.
    /// </remarks>
    public static class QuizRounds
    {
        /// <summary>
        ///     The number of questions in a full round.
        /// </summary>
        public const int QuestionsPerRound = 5;

        /// <summary>
        ///     The number of solved questions that unlocks the next round.
        /// </summary>
        public const int RequiredCorrect = 3;

        /// <summary>
        ///     Gets the number of rounds for a number of questions.
        /// </summary>
        /// <param name="questionCount">The number of questions in the session.</param>
        /// <returns>The number of rounds, the last one possibly shorter.</returns>
        public static int Count(int questionCount) => (Math.Max(questionCount, 0) + QuestionsPerRound - 1) / QuestionsPerRound;

        /// <summary>
        ///     Gets the questions of a round in session order.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <param name="round">The zero-based round index.</param>
        /// <returns>The up to five questions of the round, or an empty list when the round does not exist.</returns>
        public static IReadOnlyList<QuizQuestion> Questions(IReadOnlyList<QuizQuestion> questions, int round)
        {
            var result = new List<QuizQuestion>(QuestionsPerRound);
            for (var index = round * QuestionsPerRound; round >= 0 && index < questions.Count && index < (round + 1) * QuestionsPerRound; index++)
            {
                result.Add(questions[index]);
            }

            return result;
        }

        /// <summary>
        ///     Gets the number of solved questions in a round.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <param name="round">The zero-based round index.</param>
        /// <returns>The number of solved questions in the round.</returns>
        public static int Solved(IReadOnlyList<QuizQuestion> questions, int round)
        {
            var solved = 0;
            foreach (var question in Questions(questions, round))
            {
                if (question.IsSolved)
                {
                    solved++;
                }
            }

            return solved;
        }

        /// <summary>
        ///     Gets the number of solved questions a round needs before the next round is unlocked.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <param name="round">The zero-based round index.</param>
        /// <returns><see cref="RequiredCorrect"/>, or the size of a shorter last round.</returns>
        public static int Required(IReadOnlyList<QuizQuestion> questions, int round) =>
            Math.Min(RequiredCorrect, Questions(questions, round).Count);

        /// <summary>
        ///     Gets the highest unlocked round.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <returns>The zero-based index of the last round the player may open.</returns>
        public static int HighestUnlocked(IReadOnlyList<QuizQuestion> questions)
        {
            var last = Math.Max(Count(questions.Count) - 1, 0);
            var round = 0;
            while (round < last && Solved(questions, round) >= Required(questions, round))
            {
                round++;
            }

            return round;
        }
    }
}
