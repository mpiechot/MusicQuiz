#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Persists question order and answers for the local player bound to this store and the selected pack.
    /// </summary>
    public interface IQuizProgressStore
    {
        /// <summary>
        ///     Restores a pack session and assigns stable positions to questions without a saved position.
        /// </summary>
        /// <param name="packId">The stable identifier of the installed pack.</param>
        /// <param name="cancellationToken">The token that cancels opening the session.</param>
        /// <returns>The session after any new positions have been saved.</returns>
        Task<QuizSession> OpenAsync(Guid packId, CancellationToken cancellationToken);

        /// <summary>
        ///     Saves the current progress of one question in an opened pack.
        /// </summary>
        /// <param name="packId">The stable identifier of the opened pack.</param>
        /// <param name="progress">The question progress to save.</param>
        /// <returns>A task that completes after the update has been committed.</returns>
        Task SaveAsync(Guid packId, QuestionProgress progress);

        /// <summary>
        ///     Clears a profile's saved ordering and question progress for one pack.
        /// </summary>
        /// <param name="packId">The stable identifier of the pack to reset.</param>
        /// <param name="cancellationToken">The token that cancels the reset before it is committed.</param>
        /// <returns>A task that completes after the reset has been committed.</returns>
        Task ResetAsync(Guid packId, CancellationToken cancellationToken);
    }
}
