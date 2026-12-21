#nullable enable

using System.Threading;
using System.Threading.Tasks;

namespace Musicmania.Questions
{
    /// <summary>Persists progress independently per local profile and installed pack.</summary>
    public interface IQuizProgressStore
    {
        Task<QuizSession> OpenAsync(string profileId, string packId, CancellationToken token);

        Task SaveAsync(string profileId, string packId, QuestionProgress progress);

        Task ResetAsync(string profileId, string packId, CancellationToken token);
    }
}
