#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.Exceptions;
using Musicmania.ResourceManagement;
using UnityEngine;

namespace Musicmania
{
    /// <summary>Plays and owns the lease of the current quiz clip.</summary>
    public sealed class AudioPlayer : MonoBehaviour
    {
        [SerializeField]
        private AudioSource? audioSource;

        private CancellationTokenSource? loading;
        private ResourceLease<AudioClip>? clip;
        private ResourceHandle<AudioClip>? currentHandle;

        private AudioSource Source => SerializeFieldNotAssignedException.ThrowIfNull(audioSource);

        /// <summary>Loads the selected clip and replaces any previous playback.</summary>
        /// <param name="handle">The clip handle.</param>
        /// <returns>Whether playback started before the request was replaced or cancelled.</returns>
        public async UniTask<bool> LoadAndPlayAsync(ResourceHandle<AudioClip> handle)
        {
            if (currentHandle == handle && clip != null)
            {
                Restart();
                return true;
            }

            Stop();
            using var request = new CancellationTokenSource();
            loading = request;
            try
            {
                var acquired = await handle.AcquireAsync(request.Token);
                if (loading != request || request.IsCancellationRequested)
                {
                    acquired.Dispose();
                    return false;
                }

                clip = acquired;
                currentHandle = handle;
                Source.clip = acquired.Asset;
                Source.Play();
                return true;
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested)
            {
                return false;
            }
            finally
            {
                if (loading == request)
                {
                    loading = null;
                }
            }
        }

        /// <summary>Cancels pending audio and releases the active clip.</summary>
        public void Stop()
        {
            var request = loading;
            loading = null;
            request?.Cancel();

            if (audioSource != null)
            {
                audioSource.Stop();
                audioSource.clip = null;
            }

            clip?.Dispose();
            clip = null;
            currentHandle = null;
        }

        /// <summary>Starts the current clip from the beginning.</summary>
        public void Restart()
        {
            if (clip != null)
            {
                Source.Stop();
                Source.Play();
            }
        }

        private void OnDestroy() => Stop();
    }
}
