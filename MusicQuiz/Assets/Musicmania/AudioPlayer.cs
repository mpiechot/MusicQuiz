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

        /// <summary>
        ///     Gets a value indicating whether a loaded clip is paused.
        /// </summary>
        public bool IsPaused { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the loaded clip is audible right now; false after it played to the end.
        /// </summary>
        public bool IsPlaying => clip != null && audioSource != null && audioSource.isPlaying;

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
            IsPaused = false;
        }

        /// <summary>
        ///     Pauses the loaded clip at its current position.
        /// </summary>
        public void Pause()
        {
            if (clip != null && Source.isPlaying)
            {
                Source.Pause();
                IsPaused = true;
            }
        }

        /// <summary>
        ///     Continues a paused clip from its position.
        /// </summary>
        public void Resume()
        {
            if (clip != null && IsPaused)
            {
                Source.UnPause();
                IsPaused = false;
            }
        }

        /// <summary>Starts the current clip from the beginning.</summary>
        public void Restart()
        {
            if (clip != null)
            {
                Source.Stop();
                Source.Play();
                IsPaused = false;
            }
        }

        /// <summary>
        ///     Plays a short sound effect over the current clip without replacing it.
        /// </summary>
        /// <param name="effect">The effect clip.</param>
        public void PlayEffect(AudioClip effect) => Source.PlayOneShot(effect);

        private void OnDestroy() => Stop();
    }
}
