#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Coalesces pending progress for a profile and retains failed writes for retry.
    /// </summary>
    public sealed class ProgressWriteQueue
    {
        private readonly IQuizProgressStore store;
        private readonly string profileId;
        private readonly SemaphoreSlim writer = new(1, 1);
        private readonly Dictionary<(string Pack, string Question), QuestionProgress> pending = new();

        /// <summary>
        ///     Initializes a new instance of the <see cref="ProgressWriteQueue"/> class.
        /// </summary>
        /// <param name="store">The store that commits progress snapshots.</param>
        /// <param name="profileId">The profile whose progress is queued.</param>
        public ProgressWriteQueue(IQuizProgressStore store, string profileId)
        {
            this.store = store;
            this.profileId = profileId;
        }

        /// <summary>
        ///     Queues the latest progress for a question, replacing any older pending snapshot.
        /// </summary>
        /// <param name="packId">The pack where the progress changed.</param>
        /// <param name="progress">The latest progress of the question.</param>
        public void Enqueue(string packId, QuestionProgress progress)
        {
            lock (pending)
            {
                pending[(packId, progress.QuestionId)] = progress;
            }
        }

        /// <summary>
        ///     Writes pending snapshots in sequence. A failed write propagates its exception
        ///     to the caller and leaves the snapshot pending for a later attempt.
        /// </summary>
        /// <returns>A task that completes after pending progress is saved or a write fails.</returns>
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
