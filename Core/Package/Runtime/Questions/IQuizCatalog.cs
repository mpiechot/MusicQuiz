#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Musicmania.Data.Categories;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Supplies category summaries and the questions in a selected category.
    /// </summary>
    public interface IQuizCatalog
    {
        /// <summary>Loads the categories displayed in the main menu.</summary>
        /// <param name="cancellationToken">The token for the current load.</param>
        /// <returns>The category summaries.</returns>
        Task<IReadOnlyList<CategoryData>> LoadCategoriesAsync(CancellationToken cancellationToken);

        /// <summary>Loads the questions in a selected category.</summary>
        /// <param name="categoryId">The stable category identifier.</param>
        /// <param name="cancellationToken">The token for the current load.</param>
        /// <returns>The question definitions.</returns>
        Task<IReadOnlyList<QuestionData>> LoadQuestionsAsync(string categoryId, CancellationToken cancellationToken);
    }
}
