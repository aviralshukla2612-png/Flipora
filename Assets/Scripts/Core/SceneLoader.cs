#pragma warning disable 0649
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Flipora.Core
{
    /// <summary>
    /// Asynchronous scene loading controller with progress reporting,
    /// duplicate-request protection, and transition overlay support.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        private static SceneLoader s_instance;

        [Header("Transition Settings")]
        [Tooltip("Optional CanvasGroup used for screen fading during scene transitions.")]
        [SerializeField] private CanvasGroup _transitionFader;

        [Tooltip("Duration of fade out and fade in transitions in seconds.")]
        [SerializeField] private float _fadeDuration = 0.25f;

        private bool _isLoading = false;
        private string _activeSceneName;

        #region Events

        public static event Action<string> OnSceneLoadStarted;
        public static event Action<float> OnSceneLoadProgress;
        public static event Action<string> OnSceneLoadCompleted;
        public static event Action<string, string> OnSceneLoadFailed;

        #endregion

        #region Properties

        public static SceneLoader Instance => s_instance;
        public bool IsLoading => _isLoading;
        public string ActiveSceneName => _activeSceneName;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (s_instance == null)
            {
                s_instance = this;
                _activeSceneName = SceneManager.GetActiveScene().name;
            }
            else if (s_instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (_transitionFader != null)
            {
                _transitionFader.alpha = 0f;
                _transitionFader.blocksRaycasts = false;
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

        #region Public Methods

        /// <summary>
        /// Initiates asynchronous loading of the specified target scene.
        /// </summary>
        /// <param name="sceneName">Target scene name from SceneNames.</param>
        /// <param name="onComplete">Optional completion callback.</param>
        /// <param name="minDuration">Optional minimum transition duration to prevent visual jarring.</param>
        public void LoadScene(string sceneName, Action onComplete = null, float minDuration = 0f)
        {
            if (_isLoading)
            {
                Debug.LogWarning($"[SceneLoader] Rejected load request for '{sceneName}': another scene is currently loading.");
                return;
            }

            if (!SceneNames.IsValidScene(sceneName))
            {
                string errorMsg = $"Scene '{sceneName}' is not registered in SceneNames.";
                Debug.LogError($"[SceneLoader] {errorMsg}");
                OnSceneLoadFailed?.Invoke(sceneName, errorMsg);
                return;
            }

            StartCoroutine(LoadSceneRoutine(sceneName, onComplete, minDuration));
        }

        #endregion

        #region Coroutines

        private IEnumerator LoadSceneRoutine(string sceneName, Action onComplete, float minDuration)
        {
            _isLoading = true;
            OnSceneLoadStarted?.Invoke(sceneName);

            // Fade to transition veil if configured
            if (_transitionFader != null && _fadeDuration > 0f)
            {
                _transitionFader.blocksRaycasts = true;
                yield return StartCoroutine(FadeRoutine(0f, 1f, _fadeDuration));
            }

            float startTime = Time.unscaledTime;
            AsyncOperation asyncOp = null;

            try
            {
                asyncOp = SceneManager.LoadSceneAsync(sceneName);
            }
            catch (Exception ex)
            {
                _isLoading = false;
                Debug.LogError($"[SceneLoader] Exception while loading scene '{sceneName}': {ex.Message}");
                OnSceneLoadFailed?.Invoke(sceneName, ex.Message);

                if (_transitionFader != null)
                {
                    _transitionFader.blocksRaycasts = false;
                    _transitionFader.alpha = 0f;
                }
                yield break;
            }

            if (asyncOp == null)
            {
                _isLoading = false;
                string failMsg = $"Scene '{sceneName}' failed to initialize async operation. Check build settings.";
                Debug.LogError($"[SceneLoader] {failMsg}");
                OnSceneLoadFailed?.Invoke(sceneName, failMsg);
                yield break;
            }

            // Report progress until scene is loaded
            while (!asyncOp.isDone)
            {
                // asyncOp.progress goes 0.0 to 0.9 before activation
                float progress = Mathf.Clamp01(asyncOp.progress / 0.9f);
                OnSceneLoadProgress?.Invoke(progress);
                yield return null;
            }

            OnSceneLoadProgress?.Invoke(1.0f);
            _activeSceneName = sceneName;

            // Wait out remaining time if minimum duration was requested
            float elapsed = Time.unscaledTime - startTime;
            if (minDuration > 0f && elapsed < minDuration)
            {
                yield return new WaitForSecondsRealtime(minDuration - elapsed);
            }

            // Fade back in
            if (_transitionFader != null && _fadeDuration > 0f)
            {
                yield return StartCoroutine(FadeRoutine(1f, 0f, _fadeDuration));
                _transitionFader.blocksRaycasts = false;
            }

            _isLoading = false;
            OnSceneLoadCompleted?.Invoke(sceneName);
            onComplete?.Invoke();
        }

        private IEnumerator FadeRoutine(float fromAlpha, float toAlpha, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _transitionFader.alpha = Mathf.Lerp(fromAlpha, toAlpha, elapsed / duration);
                yield return null;
            }
            _transitionFader.alpha = toAlpha;
        }

        #endregion
    }
}
