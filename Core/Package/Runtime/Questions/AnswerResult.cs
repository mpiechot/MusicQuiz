#nullable enable

namespace Musicmania.Questions
{
    /// <summary>Describes the result of an answer in the active quiz.</summary>
    public enum AnswerResult
    {
        /// <summary>No nonempty answer has been submitted.</summary>
        Unanswered,

        /// <summary>The submitted answer matches the solution.</summary>
        Correct,

        /// <summary>The submitted answer is within the existing edit-distance threshold.</summary>
        Close,

        /// <summary>The submitted answer differs from the solution.</summary>
        Incorrect,
    }
}
