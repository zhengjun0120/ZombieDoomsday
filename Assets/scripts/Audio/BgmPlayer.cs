// @trace DR-186 FR-17 SYS-14
namespace ZombieDoomsday.Audio
{
    using UnityEngine;

    /// <summary>
    /// Looping background-music source with short fade-out / fade-in transitions between
    /// tracks. Uses unscaled time so fades finish even while the session is paused; the
    /// global master volume is applied by AudioListener.volume (MasterVolume.Apply).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BgmPlayer : MonoBehaviour
    {
        [SerializeField] private float volume = 0.7f;
        [SerializeField] private float fadeOutSeconds = 0.22f;
        [SerializeField] private float fadeInSeconds = 0.3f;

        private AudioSource source;
        private AudioClip targetClip;
        private AudioClip nextClip;
        private float currentVolume;
        private int fadeDirection;

        public float Volume => volume;
        public AudioClip TargetClip => targetClip;
        public bool IsPlaying => source != null && source.isPlaying;
        public bool IsSwitching => fadeDirection != 0;

        private void Awake()
        {
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.volume = 0f;
                source.dopplerLevel = 0f;
                source.priority = 0;
                source.ignoreListenerPause = true;
            }
        }

        /// <summary>
        /// Requests the given looping clip. A null clip silences the player; requesting the
        /// current target again is a no-op. Any other request fades the old loop out first,
        /// then fades the new loop in.
        /// </summary>
        public void Play(AudioClip clip)
        {
            if (clip == null)
            {
                Stop();
                return;
            }

            if (clip == targetClip && fadeDirection >= 0)
            {
                return;
            }

            if (fadeDirection < 0 && clip == nextClip)
            {
                return;
            }

            if (source != null && source.isPlaying && currentVolume > 0.001f)
            {
                nextClip = clip;
                targetClip = clip;
                fadeDirection = -1;
                return;
            }

            StartClipImmediate(clip);
        }

        public void Stop()
        {
            if (source != null)
            {
                source.Stop();
                source.clip = null;
                source.volume = 0f;
            }

            targetClip = null;
            nextClip = null;
            currentVolume = 0f;
            fadeDirection = 0;
        }

        private void StartClipImmediate(AudioClip clip)
        {
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            source.time = 0f;
            source.Play();
            currentVolume = 0f;
            fadeDirection = 1;
            targetClip = clip;
            nextClip = null;
        }

        private void Update()
        {
            if (source == null || fadeDirection == 0)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (fadeDirection < 0)
            {
                currentVolume -= dt / Mathf.Max(0.01f, fadeOutSeconds);
                if (currentVolume <= 0f)
                {
                    currentVolume = 0f;
                    source.volume = 0f;
                    source.Stop();
                    AudioClip waiting = nextClip;
                    nextClip = null;
                    if (waiting != null)
                    {
                        StartClipImmediate(waiting);
                    }
                    else
                    {
                        targetClip = null;
                        fadeDirection = 0;
                    }

                    return;
                }

                source.volume = currentVolume * volume;
                return;
            }

            currentVolume = Mathf.Min(1f, currentVolume + dt / Mathf.Max(0.01f, fadeInSeconds));
            source.volume = currentVolume * volume;
            if (currentVolume >= 1f)
            {
                fadeDirection = 0;
            }
        }
    }
}
