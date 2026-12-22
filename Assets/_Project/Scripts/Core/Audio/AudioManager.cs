using UnityEngine;

namespace Core.Audio
{
    /// <summary>
    /// Reusable audio manager for SFX and looping background music.
    /// Safe to copy into any future Unity 2D game.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip defaultMusicClip;

        private bool musicEnabled = true;
        private bool soundEnabled = true;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (defaultMusicClip != null && musicSource != null && !musicSource.isPlaying)
            {
                PlayMusic(defaultMusicClip, 0.35f);
            }
        }

        public void SetMusicEnabled(bool enabled)
        {
            musicEnabled = enabled;
            if (musicSource != null)
            {
                musicSource.mute = !musicEnabled;
            }
        }

        public void SetSoundEnabled(bool enabled)
        {
            soundEnabled = enabled;
        }

        public void PlayMusic(AudioClip clip, float volume = 0.4f)
        {
            if (musicSource == null || clip == null) return;
            musicSource.clip = clip;
            musicSource.volume = volume;
            musicSource.loop = true;
            musicSource.mute = !musicEnabled;
            musicSource.Play();
        }

        public void PlaySFX(AudioClip clip, float volume = 0.8f)
        {
            if (!soundEnabled || sfxSource == null || clip == null) return;
            sfxSource.PlayOneShot(clip, volume);
        }
    }
}
