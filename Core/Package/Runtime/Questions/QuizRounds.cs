#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Splits a session into rounds of five questions per difficulty and decides which rounds are unlocked.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///     Rounds are formed per difficulty, from the easiest to the hardest, so a round never mixes two difficulties.
    ///     Within a difficulty the questions keep their session order; questions added later by a pack update land in
    ///     their own difficulty.
    ///     </para>
    ///     <para>
    ///     Within a difficulty, a round unlocks when every earlier round of that difficulty has
    ///     <see cref="RequiredCorrect"/> solved questions, or all of them when it has fewer. The first round of a
    ///     difficulty unlocks when the previous difficulty is unlocked and at least <see cref="RequiredShare"/> of its
    ///     questions are solved (rounded up). The very first round is always unlocked.
    ///     </para>
    ///     <para>
    ///     The share alone opens the next difficulty, so a later round of the previous difficulty can stay locked
    ///     while the next difficulty is already open. Navigation therefore moves between unlocked rounds, not indexes.
    ///     </para>
    /// </remarks>
    public static class QuizRounds
    {
        /// <summary>
        ///     The number of questions in a full round.
        /// </summary>
        public const int QuestionsPerRound = 5;

        /// <summary>
        ///     The number of solved questions that unlocks the next round of the same difficulty.
        /// </summary>
        public const int RequiredCorrect = 3;

        /// <summary>
        ///     The share of solved questions of a difficulty that unlocks the next difficulty.
        /// </summary>
        public const double RequiredShare = 0.7;

        /// <summary>
        ///     Gets the number of rounds of a session.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <returns>The number of rounds over all difficulties.</returns>
        public static int Count(IReadOnlyList<QuizQuestion> questions) => Split(questions).Count;

        /// <summary>
        ///     Gets the questions of a round in session order.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <param name="round">The zero-based round index.</param>
        /// <returns>The up to five questions of the round, or an empty list when the round does not exist.</returns>
        public static IReadOnlyList<QuizQuestion> Questions(IReadOnlyList<QuizQuestion> questions, int round)
        {
            var rounds = Split(questions);
            return round >= 0 && round < rounds.Count ? rounds[round] : Array.Empty<QuizQuestion>();
        }

        /// <summary>
        ///     Gets the number the first question of a round shows; the questions are numbered in round order.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <param name="round">The zero-based round index.</param>
        /// <returns>One more than the number of questions in all earlier rounds.</returns>
        /// <remarks>
        ///     The saved positions of a session can have gaps within a difficulty, for example after a pack update
        ///     moved a question to another difficulty or appended new questions. The shown numbers therefore count
        ///     the rounds instead of using <see cref="QuizQuestion.Number"/>.
        /// </remarks>
        public static int FirstNumber(IReadOnlyList<QuizQuestion> questions, int round)
        {
            var rounds = Split(questions);
            var number = 1;
            for (var index = 0; index < round && index < rounds.Count; index++)
            {
                number += rounds[index].Count;
            }

            return number;
        }

        /// <summary>
        ///     Gets the difficulty of a round.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <param name="round">The zero-based round index.</param>
        /// <returns>The difficulty of the round's questions, or <see langword="null"/> when the round does not exist.</returns>
        public static QuestionDifficulty? Difficulty(IReadOnlyList<QuizQuestion> questions, int round)
        {
            var roundQuestions = Questions(questions, round);
            return roundQuestions.Count == 0 ? null : roundQuestions[0].Definition.Difficulty;
        }

        /// <summary>
        ///     Gets the number of solved questions in a round.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <param name="round">The zero-based round index.</param>
        /// <returns>The number of solved questions in the round.</returns>
        public static int Solved(IReadOnlyList<QuizQuestion> questions, int round) => Questions(questions, round).Count(question => question.IsSolved);

        /// <summary>
        ///     Gets the number of solved questions a round needs before the next round of its difficulty is unlocked.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <param name="round">The zero-based round index.</param>
        /// <returns><see cref="RequiredCorrect"/>, or the size of a shorter round.</returns>
        public static int Required(IReadOnlyList<QuizQuestion> questions, int round) =>
            Math.Min(RequiredCorrect, Questions(questions, round).Count);

        /// <summary>
        ///     Gets the progress of a difficulty towards unlocking the next one.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <param name="difficulty">The difficulty.</param>
        /// <returns>The solved and total questions of the difficulty and the solved questions it needs.</returns>
        public static DifficultyProgress Progress(IReadOnlyList<QuizQuestion> questions, QuestionDifficulty difficulty)
        {
            var total = 0;
            var solved = 0;
            foreach (var question in questions.Where(question => question.Definition.Difficulty == difficulty))
            {
                total++;
                solved += question.IsSolved ? 1 : 0;
            }

            return new DifficultyProgress(difficulty, solved, total, (int)Math.Ceiling(total * RequiredShare));
        }

        /// <summary>
        ///     Gets the first round of the next harder difficulty after a round.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <param name="round">The zero-based round index.</param>
        /// <returns>The zero-based index of that round, or -1 when the round belongs to the hardest difficulty.</returns>
        public static int NextDifficultyRound(IReadOnlyList<QuizQuestion> questions, int round)
        {
            var current = Difficulty(questions, round);
            var count = Count(questions);
            for (var index = Math.Max(round + 1, 0); current != null && index < count; index++)
            {
                if (Difficulty(questions, index) != current)
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>
        ///     Gets which rounds are unlocked.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <returns>One flag per round, in round order.</returns>
        public static bool[] Unlocked(IReadOnlyList<QuizQuestion> questions)
        {
            var rounds = Split(questions);
            var unlocked = new bool[rounds.Count];
            var difficultyOpen = true;
            for (var round = 0; round < rounds.Count; round++)
            {
                var difficulty = rounds[round][0].Definition.Difficulty;
                if (round == 0 || rounds[round - 1][0].Definition.Difficulty != difficulty)
                {
                    // The first round of a difficulty depends on the share solved in the previous difficulty.
                    if (round > 0)
                    {
                        var previous = Progress(questions, rounds[round - 1][0].Definition.Difficulty);
                        difficultyOpen = difficultyOpen && previous.Solved >= previous.Required;
                    }

                    unlocked[round] = difficultyOpen;
                }
                else
                {
                    var before = rounds[round - 1];
                    unlocked[round] = unlocked[round - 1] && before.Count(question => question.IsSolved) >= Math.Min(RequiredCorrect, before.Count);
                }
            }

            return unlocked;
        }

        /// <summary>
        ///     Gets whether a round is unlocked.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <param name="round">The zero-based round index.</param>
        /// <returns>Whether the round exists and the player may open it.</returns>
        public static bool IsUnlocked(IReadOnlyList<QuizQuestion> questions, int round)
        {
            var unlocked = Unlocked(questions);
            return round >= 0 && round < unlocked.Length && unlocked[round];
        }

        /// <summary>
        ///     Gets the highest unlocked round.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <returns>The zero-based index of the last round the player may open.</returns>
        public static int HighestUnlocked(IReadOnlyList<QuizQuestion> questions) => Math.Max(Array.LastIndexOf(Unlocked(questions), true), 0);

        /// <summary>
        ///     Gets the nearest unlocked round in a direction, skipping locked rounds.
        /// </summary>
        /// <param name="questions">The questions of the session.</param>
        /// <param name="round">The zero-based index of the current round.</param>
        /// <param name="direction">1 to look forward, -1 to look back.</param>
        /// <returns>The zero-based index of that round, or -1 when there is none.</returns>
        public static int NearestUnlocked(IReadOnlyList<QuizQuestion> questions, int round, int direction)
        {
            var unlocked = Unlocked(questions);
            for (var index = round + Math.Sign(direction); direction != 0 && index >= 0 && index < unlocked.Length; index += Math.Sign(direction))
            {
                if (unlocked[index])
                {
                    return index;
                }
            }

            return -1;
        }

        private static List<IReadOnlyList<QuizQuestion>> Split(IReadOnlyList<QuizQuestion> questions)
        {
            var rounds = new List<IReadOnlyList<QuizQuestion>>();

            // OrderBy is stable, so each difficulty keeps the session order.
            foreach (var group in questions.GroupBy(question => question.Definition.Difficulty).OrderBy(group => group.Key))
            {
                var members = group.ToList();
                for (var start = 0; start < members.Count; start += QuestionsPerRound)
                {
                    rounds.Add(members.GetRange(start, Math.Min(QuestionsPerRound, members.Count - start)));
                }
            }

            return rounds;
        }
    }
}
