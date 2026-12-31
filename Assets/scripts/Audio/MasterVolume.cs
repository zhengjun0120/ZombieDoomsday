namespace ZombieDoomsday.Audio
{
    using UnityEngine;

    public static class MasterVolume
    {
        private const string Key = "Audio.MasterVolume";

        public static int Percent
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Key, 80), 0, 100);
            set
            {
                PlayerPrefs.SetInt(Key, Mathf.Clamp(value, 0, 100));
                Apply();
            }
        }

        // Wwise scenes have an AkAudioListener. The extra 2D clips need a Unity listener too.
        public static void Initialize()
        {
            Camera camera = Camera.main;
            if (camera != null && Object.FindObjectOfType<AudioListener>() == null)
                camera.gameObject.AddComponent<AudioListener>();
            Apply();
        }

        // Combat initializes Wwise in Awake, after the first visit to the menu.
        public static void Apply()
        {
            float gain = Percent / 100f;
            AudioListener.volume = gain;
            if (AkSoundEngine.IsInitialized())
            {
                AkSoundEngine.SetOutputVolume(0, gain);
            }
        }
    }
}
