#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Keeps the latest unsaved answer and hint state for each question.
    ///     Quiz navigation and app lifecycle callbacks share this queue when requesting a save.
    /// </summary>
    public sealed class ProgressWriteQueue
    {
        private readonly IQuizProgressStore store;
        private readonly SemaphoreSlim writer = new(1, 1);
        private readonly Dictionary<(Guid PackId, Guid QuestionId), QuestionProgress> pending = new();

        /// <summary>
        ///     Initializes a new instance of the <see cref="ProgressWriteQueue"/> class.
        /// </summary>
        /// <param name="store">The store that commits progress snapshots.</param>
        public ProgressWriteQueue(IQuizProgressStore store)
        {
            this.store = store;
        }

        /// <summary>
        ///     Queues the latest progress for a question, replacing any older pending snapshot.
        /// </summary>
        /// <param name="packId">The pack where the progress changed.</param>
        /// <param name="progress">The latest progress of the question.</param>
        public void Enqueue(Guid packId, QuestionProgress progress)
        {
            lock (pending)
            {
                pending[(packId, progress.QuestionId)] = progress;
            }
        }

        /// <summary>
        ///     Checks whether a pack still has progress that has not been committed.
        /// </summary>
        /// <param name="packId">The pack whose pending progress to check.</param>
        /// <returns>Whether at least one progress snapshot is still queued.</returns>
        public bool HasPending(Guid packId)
        {
            lock (pending)
            {
                return pending.Keys.Any(key => key.PackId == packId);
            }
        }

        /// <summary>
        ///     Writes pending snapshots in sequence. A failed write propagates its exception
        ///     to the caller and leaves the snapshot pending for a later attempt.
        /// </summary>
        /// <returns>A task that completes after pending progress is saved or a write fails.</returns>
        public async Task FlushAsync()
        {
            // Hold the writer semaphore across selection, commit and removal. If an
            // autosave and an exit flush both read the queue during an awaited write,
            // they could both take the same snapshot and race to remove it.
            // The queue lock alone cannot protect this sequence across the await.
            await writer.WaitAsync().ConfigureAwait(false);
            try
            {
                while (true)
                {
                    KeyValuePair<(Guid PackId, Guid QuestionId), QuestionProgress> entry;
                    lock (pending)
                    {
                        if (pending.Count == 0)
                        {
                            return;
                        }

                        entry = pending.First();
                    }

                    await store.SaveAsync(entry.Key.PackId, entry.Value).ConfigureAwait(false);
                    lock (pending)
                    {
                        // A newer snapshot may have been queued while the previous write was in flight.
                        if (pending.TryGetValue(entry.Key, out var latest) && ReferenceEquals(latest, entry.Value))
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
