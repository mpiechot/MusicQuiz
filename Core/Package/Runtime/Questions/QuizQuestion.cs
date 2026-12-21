#nullable enable

using System;
using System.Linq;
using Musicmania.Extensions;

namespace Musicmania.Questions
{
    /// <summary>Represents a numbered question and its state in the current category.</summary>
    public sealed class QuizQuestion
    {
        private const int CloseAnswerDistance = 3;
        private readonly string[] hints;
        private int revealedHintCount;

        /// <summary>
        ///     Initializes a new instance of the <see cref="QuizQuestion"/> class.
        /// </summary>
        /// <param name="number">The position assigned when the category was first opened.</param>
        /// <param name="definition">The question definition supplied by the catalog.</param>
        internal QuizQuestion(int number, QuestionData definition)
        {
            Number = number;
            Definition = definition;
            hints = definition.Tipps.Where(hint => !string.IsNullOrWhiteSpace(hint) && hint.Trim() != "?").ToArray();
        }

        /// <summary>Gets the stable display number for the current app run.</summary>
        public int Number { get; }

        /// <summary>Gets the question definition.</summary>
        public QuestionData Definition { get; }

        /// <summary>Gets the last answer submitted in this session.</summary>
        public string Answer { get; private set; } = string.Empty;

        /// <summary>Gets the result of the latest attempt.</summary>
        public AnswerResult Result { get; private set; }

        /// <summary>Gets a value indicating whether another hint can be revealed.</summary>
        public bool HasNextHint => revealedHintCount < hints.Length;

        /// <summary>Gets the most recently revealed hint.</summary>
        public string? CurrentHint => revealedHintCount == 0 ? null : hints[revealedHintCount - 1];

        /// <summary>Evaluates and remembers a nonempty answer.</summary>
        /// <param name="answer">The submitted text.</param>
        public void SubmitAnswer(string answer)
        {
            var candidate = answer.Trim();
            if (candidate.Length == 0)
            {
                return;
            }

            Answer = candidate;
            var solution = Definition.Solution.Trim();
            if (string.Equals(solution, candidate, StringComparison.OrdinalIgnoreCase))
            {
                Result = AnswerResult.Correct;
                return;
            }

            Result = solution.LevenshteinDistance(candidate) <= CloseAnswerDistance
                ? AnswerResult.Close
                : AnswerResult.Incorrect;
        }

        /// <summary>Reveals the next available hint.</summary>
        public void RevealHint()
        {
            if (HasNextHint)
            {
                revealedHintCount++;
            }
        }
    }
}
