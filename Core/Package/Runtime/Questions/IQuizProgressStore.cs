#nullable enable

using System.Threading;
using System.Threading.Tasks;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Persists question order and progress independently for each profile and question pack.
    /// </summary>
    public interface IQuizProgressStore
    {
        /// <summary>
        ///     Restores a pack session and assigns stable positions to questions without a saved position.
        /// </summary>
        /// <param name="profileId">The profile whose progress is loaded.</param>
        /// <param name="packId">The stable identifier of the installed pack.</param>
        /// <param name="cancellationToken">The token that cancels opening the session.</param>
        /// <returns>The session after any new positions have been saved.</returns>
        Task<QuizSession> OpenAsync(string profileId, string packId, CancellationToken cancellationToken);

        /// <summary>
        ///     Saves the current progress of one question in an opened pack.
        /// </summary>
        /// <param name="profileId">The profile whose progress is updated.</param>
        /// <param name="packId">The stable identifier of the opened pack.</param>
        /// <param name="progress">The question progress to save.</param>
        /// <returns>A task that completes after the update has been committed.</returns>
        Task SaveAsync(string profileId, string packId, QuestionProgress progress);

        /// <summary>
        ///     Clears a profile's saved ordering and question progress for one pack.
        /// </summary>
        /// <param name="profileId">The profile whose progress is cleared.</param>
        /// <param name="packId">The stable identifier of the pack to reset.</param>
        /// <param name="cancellationToken">The token that cancels the reset before it is committed.</param>
        /// <returns>A task that completes after the reset has been committed.</returns>
        Task ResetAsync(string profileId, string packId, CancellationToken cancellationToken);
    }
}
