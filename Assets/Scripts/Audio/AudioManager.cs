using System;
using System.Collections;
using UnityEngine;

namespace Flipora.Audio
{
    /// <summary>
    /// Centralized audio controller managing BGM, SFX, and UI audio channels,
    /// volume normalization, mute toggling, and PlayerPrefs persistence.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager s_instance;

        #region PlayerPrefs Keys

        private const string PrefKeyMasterVolume = "FLIPORA_MasterVolume";
        private const string PrefKeyMusicVolume = "FLIPORA_MusicVolume";
        private const string PrefKeySFXVolume = "FLIPORA_SFXVolume";
        private const string PrefKeyMuted = "FLIPORA_IsMuted";

        #endregion

        [Header("Audio Sources")]
        [Tooltip("Audio source for background music tracks.")]
        [SerializeField] private AudioSource _musicSource;

        [Tooltip("Audio source for gameplay sound effects.")]
        [SerializeField] private AudioSource _sfxSource;

        [Tooltip("Audio source for UI clicks and menu feedback.")]
        [SerializeField] private AudioSource _uiSource;

        [Tooltip("Dedicated high-priority 2D channel for announcer voice callouts.")]
        private AudioSource _voiceSource;

        [Header("Volume Levels (0.0 to 1.0)")]
        [Range(0f, 1f)] [SerializeField] private float _masterVolume = 1.0f;
        [Range(0f, 1f)] [SerializeField] private float _musicVolume = 0.7f;
        [Range(0f, 1f)] [SerializeField] private float _sfxVolume = 0.8f;
        [SerializeField] private bool _isMuted = false;

        private Coroutine _musicFadeRoutine;

        #region Events

        public static event Action<float> OnMasterVolumeChanged;
        public static event Action<float> OnMusicVolumeChanged;
        public static event Action<float> OnSFXVolumeChanged;
        public static event Action<bool> OnMuteStateChanged;

        #endregion

        #region Properties

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance()
        {
            s_instance = null;
        }

        public static AudioManager Instance
        {
            get
            {
                if (s_instance == null)
                {
                    s_instance = UnityEngine.Object.FindFirstObjectByType<AudioManager>();
                    if (s_instance == null)
                    {
                        var go = new GameObject("[Audio_Manager]");
                        s_instance = go.AddComponent<AudioManager>();
                        s_instance.EnsureAudioSources();
                        s_instance.LoadPreferences();
                        s_instance.ApplyVolumes();
                        if (Application.isPlaying)
                        {
                            UnityEngine.Object.DontDestroyOnLoad(go);
                        }
                    }
                }
                return s_instance;
            }
        }
        public float MasterVolume => _masterVolume;
        public float MusicVolume => _musicVolume;
        public float SFXVolume => _sfxVolume;
        public bool IsMuted => _isMuted;
        public bool IsPlayingMusic => _musicSource != null && _musicSource.isPlaying;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (s_instance == null)
            {
                s_instance = this;
                EnsureAudioSources();
                LoadPreferences();
                ApplyVolumes();
                Debug.Log($"[AudioManager] Ready | Master={_masterVolume:F2}, Music={_musicVolume:F2}, SFX={_sfxVolume:F2}, Muted={_isMuted}");
            }
            else if (s_instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (_musicSource != null)
            {
                if (pauseStatus)
                {
                    _musicSource.Pause();
                }
                else if (!_isMuted && _musicSource.clip != null)
                {
                    _musicSource.UnPause();
                }
            }
        }

        private void OnDestroy()
        {
            if (s_instance == this)
            {
                s_instance = null;
            }
        }

        #endregion

        #region Public Methods - Playback

        /// <summary>
        /// Plays background music with optional cross-fading.
        /// </summary>
        public void PlayMusic(AudioClip clip, bool loop = true, float fadeDuration = 0.5f)
        {
            if (clip == null || _musicSource == null) return;

            if (_musicSource.clip == clip && _musicSource.isPlaying) return;

            if (_musicFadeRoutine != null)
            {
                StopCoroutine(_musicFadeRoutine);
            }

            if (fadeDuration > 0f && _musicSource.isPlaying)
            {
                _musicFadeRoutine = StartCoroutine(FadeMusicRoutine(clip, loop, fadeDuration));
            }
            else
            {
                _musicSource.clip = clip;
                _musicSource.loop = loop;
                _musicSource.volume = GetEffectiveMusicVolume();
                if (!_isMuted)
                {
                    _musicSource.Play();
                }
            }
        }

        /// <summary>
        /// Stops background music with optional fade-out.
        /// </summary>
        public void StopMusic(float fadeDuration = 0.5f)
        {
            if (_musicSource == null || !_musicSource.isPlaying) return;

            if (_musicFadeRoutine != null)
            {
                StopCoroutine(_musicFadeRoutine);
            }

            if (fadeDuration > 0f)
            {
                _musicFadeRoutine = StartCoroutine(FadeOutMusicRoutine(fadeDuration));
            }
            else
            {
                _musicSource.Stop();
                _musicSource.clip = null;
            }
        }

        /// <summary>
        /// Plays a sound effect one-shot.
        /// </summary>
        public void PlaySFX(AudioClip clip, float pitch = 1f)
        {
            if (clip == null || _isMuted) return;
            EnsureAudioSources();
            if (_sfxSource == null) return;

            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, GetEffectiveSFXVolume());
        }

        /// <summary>
        /// Plays a crisp announcer voice callout or match impact on a dedicated 2D un-pitched channel.
        /// </summary>
        public void PlayVoice(AudioClip clip)
        {
            if (clip == null || _isMuted) return;
            EnsureAudioSources();
            if (_voiceSource == null) return;

            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            float vol = GetEffectiveSFXVolume();
            if (vol <= 0.001f) return;
            _voiceSource.pitch = 1f;
            _voiceSource.PlayOneShot(clip, Mathf.Clamp01(vol * 1.15f));
        }

        /// <summary>
        /// Plays a UI feedback sound effect (button click, modal pop, etc.).
        /// </summary>
        public void PlayUI(AudioClip clip)
        {
            if (clip == null || _isMuted) return;
            EnsureAudioSources();
            if (_uiSource == null) return;

            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            _uiSource.PlayOneShot(clip, GetEffectiveSFXVolume());
        }

        #endregion

        #region Public Methods - Volumes & Persistence

        /// <summary>
        /// Updates the master volume level (0.0 to 1.0) and persists preference.
        /// </summary>
        public void SetMasterVolume(float volume)
        {
            _masterVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(PrefKeyMasterVolume, _masterVolume);
            ApplyVolumes();
            OnMasterVolumeChanged?.Invoke(_masterVolume);
        }

        /// <summary>
        /// Updates the music volume level (0.0 to 1.0) and persists preference.
        /// </summary>
        public void SetMusicVolume(float volume)
        {
            _musicVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(PrefKeyMusicVolume, _musicVolume);
            ApplyVolumes();
            OnMusicVolumeChanged?.Invoke(_musicVolume);
        }

        /// <summary>
        /// Updates the SFX volume level (0.0 to 1.0) and persists preference.
        /// </summary>
        public void SetSFXVolume(float volume)
        {
            _sfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(PrefKeySFXVolume, _sfxVolume);
            ApplyVolumes();
            OnSFXVolumeChanged?.Invoke(_sfxVolume);
        }

        /// <summary>
        /// Toggles global audio mute and persists preference.
        /// </summary>
        public void SetMuted(bool muted)
        {
            _isMuted = muted;
            PlayerPrefs.SetInt(PrefKeyMuted, _isMuted ? 1 : 0);
            ApplyVolumes();

            if (_isMuted && _musicSource != null && _musicSource.isPlaying)
            {
                _musicSource.Pause();
            }
            else if (!_isMuted && _musicSource != null && _musicSource.clip != null)
            {
                _musicSource.UnPause();
            }

            OnMuteStateChanged?.Invoke(_isMuted);
        }

        /// <summary>
        /// Saves all pending PlayerPrefs writes to disk.
        /// </summary>
        public void SavePreferences()
        {
            PlayerPrefs.Save();
        }

        #endregion

        #region Private Methods

        private void EnsureAudioSources()
        {
            if (_musicSource == null)
            {
                _musicSource = gameObject.AddComponent<AudioSource>();
                _musicSource.playOnAwake = false;
                _musicSource.loop = true;
            }
            _musicSource.spatialBlend = 0f;

            if (_sfxSource == null)
            {
                _sfxSource = gameObject.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
                _sfxSource.loop = false;
            }
            _sfxSource.spatialBlend = 0f;

            if (_uiSource == null)
            {
                _uiSource = gameObject.AddComponent<AudioSource>();
                _uiSource.playOnAwake = false;
                _uiSource.loop = false;
            }
            _uiSource.spatialBlend = 0f;

            if (_voiceSource == null)
            {
                _voiceSource = gameObject.AddComponent<AudioSource>();
                _voiceSource.playOnAwake = false;
                _voiceSource.loop = false;
                _voiceSource.priority = 8;
            }
            _voiceSource.spatialBlend = 0f;
        }

        private void LoadPreferences()
        {
            _masterVolume = PlayerPrefs.GetFloat(PrefKeyMasterVolume, 1.0f);
            _musicVolume = PlayerPrefs.GetFloat(PrefKeyMusicVolume, 0.7f);
            _sfxVolume = PlayerPrefs.GetFloat(PrefKeySFXVolume, 0.8f);
            _isMuted = PlayerPrefs.GetInt(PrefKeyMuted, 0) == 1;
        }

        private void ApplyVolumes()
        {
            if (_musicSource != null)
            {
                _musicSource.volume = GetEffectiveMusicVolume();
            }

            // Keep PlayOneShot sources at 1.0f so PlayOneShot scale is applied ONCE (not squared).
            if (_sfxSource != null)
            {
                _sfxSource.volume = 1f;
            }

            if (_uiSource != null)
            {
                _uiSource.volume = 1f;
            }

            if (_voiceSource != null)
            {
                _voiceSource.volume = 1f;
            }
        }

        private float GetEffectiveMusicVolume()
        {
            return _isMuted ? 0f : _masterVolume * _musicVolume;
        }

        private float GetEffectiveSFXVolume()
        {
            return _isMuted ? 0f : _masterVolume * _sfxVolume;
        }

        private IEnumerator FadeMusicRoutine(AudioClip newClip, bool loop, float duration)
        {
            float startVolume = _musicSource.volume;
            float halfDuration = duration * 0.5f;

            // Fade out
            float elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                _musicSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / halfDuration);
                yield return null;
            }

            _musicSource.Stop();
            _musicSource.clip = newClip;
            _musicSource.loop = loop;

            if (!_isMuted)
            {
                _musicSource.Play();
            }

            // Fade in
            float targetVolume = GetEffectiveMusicVolume();
            elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                _musicSource.volume = Mathf.Lerp(0f, targetVolume, elapsed / halfDuration);
                yield return null;
            }

            _musicSource.volume = targetVolume;
            _musicFadeRoutine = null;
        }

        private IEnumerator FadeOutMusicRoutine(float duration)
        {
            float startVolume = _musicSource.volume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _musicSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
                yield return null;
            }

            _musicSource.Stop();
            _musicSource.clip = null;
            _musicFadeRoutine = null;
        }

        #endregion
    }
}
