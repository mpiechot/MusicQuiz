#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Musicmania.Questions
{
    /// <summary>Coalesces pending progress and retains failed writes for retry.</summary>
    public sealed class ProgressWriteQueue
    {
        private readonly IQuizProgressStore store;
        private readonly string profileId;
        private readonly SemaphoreSlim writer = new(1, 1);
        private readonly Dictionary<(string Pack, string Question), QuestionProgress> pending = new();

        public ProgressWriteQueue(IQuizProgressStore store, string profileId)
        {
            this.store = store;
            this.profileId = profileId;
        }

        public void Enqueue(string packId, QuestionProgress progress)
        {
            lock (pending)
            {
                pending[(packId, progress.QuestionId)] = progress;
            }
        }

        public async Task FlushAsync()
        {
            await writer.WaitAsync().ConfigureAwait(false);
            try
            {
                while (true)
                {
                    KeyValuePair<(string Pack, string Question), QuestionProgress> entry;
                    lock (pending)
                    {
                        if (pending.Count == 0)
                        {
                            return;
                        }

                        entry = pending.First();
                    }

                    await store.SaveAsync(profileId, entry.Key.Pack, entry.Value).ConfigureAwait(false);
                    lock (pending)
                    {
                        if (pending[entry.Key] == entry.Value)
                        {
                            pending.Remove(entry.Key);
                        }
                    }
                }
            }
            finally
            {
                writer.Release();
            }
        }
    }
}
