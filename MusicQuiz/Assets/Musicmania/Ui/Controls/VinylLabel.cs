#nullable enable

namespace Musicmania.Ui.Controls
{
    /// <summary>
    ///     Lists the label color schemes of a <see cref="VinylRecord"/>.
    /// </summary>
    public enum VinylLabel
    {
        /// <summary>
        ///     The gray label of an unanswered question.
        /// </summary>
        Neutral,

        /// <summary>
        ///     The gold label of the selected question.
        /// </summary>
        Selected,

        /// <summary>
        ///     The green label of a correctly answered question.
        /// </summary>
        Correct,

        /// <summary>
        ///     The violet label of the record behind a pack sleeve.
        /// </summary>
        Pack,
    }
}
