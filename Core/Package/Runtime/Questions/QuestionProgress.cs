#nullable enable

using System;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Captures the saved state of one numbered question in a pack.
    /// </summary>
    public sealed class QuestionProgress
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="QuestionProgress"/> class.
        /// </summary>
        /// <param name="questionId">The stable identifier of the question.</param>
        /// <param name="position">The one-based position in the profile's pack.</param>
        /// <param name="revision">The revision of the definition used for this snapshot.</param>
        /// <param name="answer">The most recent submitted answer.</param>
        /// <param name="result">The result of the most recent answer.</param>
        /// <param name="solved">Whether the question has been answered correctly before.</param>
        /// <param name="hints">The number of hints revealed.</param>
        public QuestionProgress(Guid questionId, int position, int revision, string answer, AnswerResult result, bool solved, int hints)
        {
            QuestionId = questionId;
            Position = position;
            Revision = revision;
            Answer = answer;
            Result = result;
            Solved = solved;
            Hints = hints;
        }

        /// <summary>
        ///     Gets the stable question identifier.
        /// </summary>
        public Guid QuestionId { get; }

        /// <summary>
        ///     Gets the one-based position assigned to the question in this pack.
        /// </summary>
        public int Position { get; }

        /// <summary>
        ///     Gets the question revision used when this state was captured.
        /// </summary>
        public int Revision { get; }

        /// <summary>
        ///     Gets the most recently submitted answer, or an empty string before the first answer.
        /// </summary>
        public string Answer { get; }

        /// <summary>
        ///     Gets the result of the most recent answer.
        /// </summary>
        public AnswerResult Result { get; }

        /// <summary>
        ///     Gets a value indicating whether any submitted answer has solved the question.
        /// </summary>
        public bool Solved { get; }

        /// <summary>
        ///     Gets the number of hints revealed so far.
        /// </summary>
        public int Hints { get; }
    }
}
