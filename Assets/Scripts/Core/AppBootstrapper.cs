#pragma warning disable 0649
using System.Collections;
using UnityEngine;
using Flipora.Audio;

namespace Flipora.Core
{
    /// <summary>
    /// Master application bootstrapper.
    /// Configures mobile framerate, display sleep settings, initializes persistent
    /// core services (SceneLoader, AudioManager), and triggers initial scene transition.
    /// </summary>
    [DisallowMultipleComponent]
    public class AppBootstrapper : MonoBehaviour
    {
        private static AppBootstrapper s_instance;

        [Header("Mobile Target Settings")]
        [Tooltip("Target framerate for mobile rendering.")]
        [SerializeField] private int _targetFrameRate = 60;

        [Tooltip("Prevent mobile device from sleeping during the game.")]
        [SerializeField] private bool _preventSleep = true;

        [Header("Bootstrap Flow")]
        [Tooltip("Automatically transition to target scene after bootstrap completes.")]
        [SerializeField] private bool _autoLoadNextScene = true;

        [Tooltip("Target scene to transition to after boot.")]
        [SerializeField] private string _nextScene = SceneNames.Auth;

        [Tooltip("Minimum time in seconds to hold boot screen for branding display.")]
        [SerializeField] private float _minBootDuration = 1.0f;

        [Header("Persistent Service References")]
        [SerializeField] private SceneLoader _sceneLoader;
        [SerializeField] private AudioManager _audioManager;

        public static AppBootstrapper Instance => s_instance;

        private void Awake()
        {
            if (s_instance == null)
            {
                s_instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeApplicationEnvironment();
            }
            else if (s_instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private IEnumerator Start()
        {
            if (_autoLoadNextScene && !string.IsNullOrEmpty(_nextScene))
            {
                yield return StartCoroutine(RunBootstrapRoutine());
            }
        }

        private void InitializeApplicationEnvironment()
        {
            // Lock target frame rate and Landscape orientation for mobile/desktop play
            Application.targetFrameRate = _targetFrameRate;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            // Prevent mobile sleep during active sessions
            if (_preventSleep)
            {
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }

            // Ensure SceneLoader component exists on root or child
            if (_sceneLoader == null)
            {
                _sceneLoader = GetComponentInChildren<SceneLoader>();
                if (_sceneLoader == null)
                {
                    _sceneLoader = gameObject.AddComponent<SceneLoader>();
                }
            }

            // Ensure AudioManager component exists on root or child
            if (_audioManager == null)
            {
                _audioManager = GetComponentInChildren<AudioManager>();
                if (_audioManager == null)
                {
                    _audioManager = gameObject.AddComponent<AudioManager>();
                }
            }

            Debug.Log($"[AppBootstrapper] Initialized at {_targetFrameRate} FPS. Platform: {Application.platform}.");
        }

        private IEnumerator RunBootstrapRoutine()
        {
            float startTime = Time.unscaledTime;

            // Wait minimum boot duration (e.g. for brand presentation)
            float elapsed = Time.unscaledTime - startTime;
            if (elapsed < _minBootDuration)
            {
                yield return new WaitForSecondsRealtime(_minBootDuration - elapsed);
            }

            if (_sceneLoader != null)
            {
                _sceneLoader.LoadScene(_nextScene);
            }
        }
    }
}
