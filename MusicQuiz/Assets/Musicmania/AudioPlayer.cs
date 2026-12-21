#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.Exceptions;
using Musicmania.ResourceManagement;
using Musicmania.Utils;
using UnityEngine;

namespace Musicmania
{
    /// <summary>
    /// Owns the audio resource reference while a clip is playing.
    /// </summary>
    public sealed class AudioPlayer : MonoBehaviour
    {
        [SerializeField]
        private AudioSource? audioSource;

        private readonly CancellableTaskCollection tasks = new();
        private ResourceHandle<AudioClip>? loadedHandle;

        private AudioSource AudioSource => SerializeFieldNotAssignedException.ThrowIfNull(audioSource);

        public void LoadAndPlay(ResourceHandle<AudioClip> audioToLoad)
        {
            if (audioToLoad == null)
            {
                throw new ArgumentNullException(nameof(audioToLoad));
            }

            if (loadedHandle == audioToLoad)
            {
                Restart();
                return;
            }

            Stop();
            tasks.StartExecution(token => LoadAndPlayAsync(audioToLoad, token));
        }

        public void Stop()
        {
            tasks.CancelExecution();
            if (audioSource != null)
            {
                audioSource.Stop();
                audioSource.clip = null;
            }

            loadedHandle?.Unload();
            loadedHandle = null;
        }

        public void Restart()
        {
            if (loadedHandle != null)
            {
                AudioSource.Stop();
                AudioSource.Play();
            }
        }

        private async UniTask LoadAndPlayAsync(ResourceHandle<AudioClip> handle, CancellationToken cancellationToken)
        {
            var clip = await handle.LoadAsync(cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                handle.Unload();
                return;
            }

            loadedHandle = handle;
            AudioSource.clip = clip;
            AudioSource.Play();
        }

        private void OnDestroy()
        {
            Stop();
            tasks.Dispose();
        }
    }
}
