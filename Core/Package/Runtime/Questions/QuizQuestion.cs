#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Musicmania.Extensions;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Represents a numbered question and its state in the current pack.
    /// </summary>
    public sealed class QuizQuestion
    {
        private const int CloseAnswerDistance = 3;
        private readonly string[] hints;
        private int revealedHintCount;

        /// <summary>
        ///     Initializes a new instance of the <see cref="QuizQuestion"/> class.
        /// </summary>
        /// <param name="number">The position assigned when the pack was first opened.</param>
        /// <param name="definition">The question definition supplied by the catalog.</param>
        /// <param name="progress">The persisted state, if available.</param>
        /// <remarks>
        ///     Internal because only <see cref="QuizSession"/> creates questions; it assigns the numbers and the order.
        /// </remarks>
        internal QuizQuestion(int number, QuestionData definition, QuestionProgress? progress = null)
        {
            Number = number;
            Definition = definition;
            hints = definition.Tipps.Where(hint => !string.IsNullOrWhiteSpace(hint) && hint.Trim() != "?").ToArray();
            if (progress != null)
            {
                Answer = progress.Answer;
                Result = progress.Result;
                IsSolved = progress.Solved;
                revealedHintCount = Math.Min(Math.Max(progress.Hints, 0), hints.Length);
            }
        }

        /// <summary>
        ///     Gets the stable display number in the current pack.
        /// </summary>
        public int Number { get; }

        /// <summary>
        ///     Gets the question definition.
        /// </summary>
        public QuestionData Definition { get; }

        /// <summary>
        ///     Gets the latest submitted answer.
        /// </summary>
        public string Answer { get; private set; } = string.Empty;

        /// <summary>
        ///     Gets the result of the latest attempt.
        /// </summary>
        public AnswerResult Result { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the question has been answered correctly at least once.
        /// </summary>
        public bool IsSolved { get; private set; }

        /// <summary>
        ///     Gets the number of usable hints; placeholders and empty entries do not count.
        /// </summary>
        public int HintCount => hints.Length;

        /// <summary>
        ///     Gets a value indicating whether another hint can be revealed.
        /// </summary>
        public bool HasNextHint => revealedHintCount < hints.Length;

        /// <summary>
        ///     Gets the revealed hints in the order of the definition, from the weakest to the strongest.
        /// </summary>
        public IReadOnlyList<string> RevealedHints => new ArraySegment<string>(hints, 0, revealedHintCount);

        /// <summary>
        ///     Evaluates and remembers a nonempty answer.
        /// </summary>
        /// <param name="answer">The submitted text.</param>
        /// <returns>Whether the answer changed the question's progress.</returns>
        public bool SubmitAnswer(string? answer)
        {
            var candidate = answer?.Trim();
            if (string.IsNullOrEmpty(candidate) || candidate == Answer)
            {
                return false;
            }

            Answer = candidate;
            var solution = Definition.Solution.Trim();
            if (string.Equals(solution, candidate, StringComparison.OrdinalIgnoreCase))
            {
                Result = AnswerResult.Correct;
                IsSolved = true;
                return true;
            }

            Result = solution.LevenshteinDistance(candidate) <= CloseAnswerDistance
                ? AnswerResult.Close
                : AnswerResult.Incorrect;
            return true;
        }

        /// <summary>
        ///     Captures the current state for persistence.
        /// </summary>
        /// <returns>The question progress to save for this profile and pack.</returns>
        public QuestionProgress CaptureProgress() =>
            new(Definition.Id, Number, Definition.Revision, Answer, Result, IsSolved, revealedHintCount);

        /// <summary>
        ///     Reveals the next available hint.
        /// </summary>
        /// <returns>Whether a new hint was revealed.</returns>
        public bool RevealHint()
        {
            if (!HasNextHint)
            {
                return false;
            }

            revealedHintCount++;
            return true;
        }
    }
}
