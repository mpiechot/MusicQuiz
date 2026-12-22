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
    }
}
