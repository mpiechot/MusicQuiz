#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.Exceptions;
using Musicmania.ResourceManagement;
using UnityEngine;

namespace Musicmania
{
    /// <summary>
    ///     Plays and owns the lease of the current quiz clip.
    /// </summary>
    public sealed class AudioPlayer : MonoBehaviour
    {
        private const float FadeInSeconds = 0.35f;
        private const float FadeOutSeconds = 0.6f;

        [SerializeField]
        private AudioSource? audioSource;

        private CancellationTokenSource? loading;
        private ResourceLease<AudioClip>? clip;
        private ResourceHandle<AudioClip>? currentHandle;
        private AudioSource effectsSource = null!;
        private float playbackVolume;

        /// <summary>
        ///     Gets a value indicating whether a loaded clip is paused.
        /// </summary>
        public bool IsPaused { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the loaded clip is audible right now; false after it played to the end.
        /// </summary>
        public bool IsPlaying => clip != null && audioSource != null && audioSource.isPlaying;

        private AudioSource Source => SerializeFieldNotAssignedException.ThrowIfNull(audioSource);

        /// <summary>
        ///     Loads the selected clip and replaces any previous playback.
        /// </summary>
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
                PlayFromBeginning();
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

        /// <summary>
        ///     Cancels pending audio and releases the active clip.
        /// </summary>
        public void Stop()
        {
            var request = loading;
            loading = null;
            request?.Cancel();

            if (audioSource != null)
            {
                audioSource.Stop();
                audioSource.clip = null;
                audioSource.volume = playbackVolume;
            }

            if (effectsSource != null)
            {
                effectsSource.Stop();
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

        /// <summary>
        ///     Starts the current clip from the beginning.
        /// </summary>
        public void Restart()
        {
            if (clip != null)
            {
                Source.Stop();
                PlayFromBeginning();
            }
        }

        /// <summary>
        ///     Plays a short sound effect over the current clip without replacing it.
        /// </summary>
        /// <param name="effect">The effect clip.</param>
        public void PlayEffect(AudioClip effect) => effectsSource.PlayOneShot(effect);

        private void Awake()
        {
            playbackVolume = Source.volume;
            effectsSource = gameObject.AddComponent<AudioSource>();
            effectsSource.playOnAwake = false;
            effectsSource.volume = playbackVolume;
            effectsSource.outputAudioMixerGroup = Source.outputAudioMixerGroup;
        }

        private void Update()
        {
            if (clip == null || !Source.isPlaying)
            {
                return;
            }

            // Use the playback cursor so the end fade follows the clip even after a pause.
            var asset = clip.Asset;
            var duration = asset.length;
            var position = Source.timeSamples / (float)asset.frequency;
            var fadeIn = Mathf.Min(FadeInSeconds, duration / 2f);
            var fadeOut = Mathf.Min(FadeOutSeconds, duration / 2f);
            var gain = Mathf.Min(position / fadeIn, (duration - position) / fadeOut);
            Source.volume = playbackVolume * Mathf.SmoothStep(0f, 1f, gain);
        }

        private void PlayFromBeginning()
        {
            Source.volume = 0f;
            Source.Play();
            IsPaused = false;
        }

        private void OnDestroy() => Stop();
    }
}
