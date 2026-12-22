#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Supplies pack summaries and the question definitions in a selected pack.
    /// </summary>
    public interface IQuizCatalog
    {
        /// <summary>
        ///     Loads the question pack summaries displayed in the main menu.
        /// </summary>
        /// <param name="cancellationToken">The token for the current load.</param>
        /// <returns>The pack summaries.</returns>
        Task<IReadOnlyList<QuestionPackSummary>> LoadPacksAsync(CancellationToken cancellationToken);

        /// <summary>
        ///     Loads the questions in a selected pack.
        /// </summary>
        /// <param name="packId">The stable pack identifier.</param>
        /// <param name="cancellationToken">The token for the current load.</param>
        /// <returns>The question definitions.</returns>
        Task<IReadOnlyList<QuestionData>> LoadQuestionsAsync(Guid packId, CancellationToken cancellationToken);

        /// <summary>
        ///     Removes packs from the catalog together with the saved progress for them.
        /// </summary>
        /// <param name="packIds">The identifiers of the packs to remove.</param>
        /// <param name="cancellationToken">The token that cancels the removal.</param>
        /// <returns>The removal operation.</returns>
        Task RemovePacksAsync(IReadOnlyCollection<Guid> packIds, CancellationToken cancellationToken);

        /// <summary>
        ///     Brings back the packs the player removed, as far as the catalog can provide them.
        /// </summary>
        /// <param name="cancellationToken">The token that cancels the operation.</param>
        /// <returns>The number of removed packs that were forgotten.</returns>
        Task<int> RestoreRemovedPacksAsync(CancellationToken cancellationToken);
    }
}
