#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Musicmania.Data.Categories;

namespace Musicmania.Questions
{
    /// <summary>
    /// Loads the categories and questions available to the quiz.
    /// </summary>
    public interface IQuizCatalog
    {
        Task<CategoriesCollectionData> LoadCategoriesAsync(CancellationToken cancellationToken);

        Task<IReadOnlyList<QuestionData>> LoadQuestionsAsync(CategoryData category, CancellationToken cancellationToken);
    }
}
