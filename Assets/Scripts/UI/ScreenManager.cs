using System;
using System.Collections.Generic;
using UnityEngine;

namespace Flipora.UI
{
    /// <summary>
    /// Coordinates screen visibility, lifecycle transitions, and active screen tracking.
    /// Works with pre-instantiated screens in a scene or dynamic screen registrations.
    /// </summary>
    public class ScreenManager : MonoBehaviour
    {
        private static ScreenManager s_instance;

        [Header("Scene Screens")]
        [Tooltip("Screens registered within this scene.")]
        [SerializeField] private List<BaseScreen> _initialScreens = new List<BaseScreen>();

        private readonly Dictionary<string, IScreen> _screens = new Dictionary<string, IScreen>();
        private IScreen _activeScreen;

        #region Events

        public event Action<IScreen> OnScreenChanged;

        #endregion

        #region Properties

        public static ScreenManager Instance => s_instance;
        public IScreen ActiveScreen => _activeScreen;
        public string ActiveScreenId => _activeScreen?.ScreenId;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (s_instance == null)
            {
                s_instance = this;
            }
            else if (s_instance != this)
            {
                Destroy(gameObject);
                return;
            }

            RegisterInitialScreens();
        }

        private void Start()
        {
            if (_activeScreen == null && _initialScreens.Count > 0 && _initialScreens[0] != null)
            {
                ShowScreen(_initialScreens[0].ScreenId);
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
        /// Registers a screen with the manager.
        /// </summary>
        public void RegisterScreen(IScreen screen)
        {
            if (screen == null || string.IsNullOrEmpty(screen.ScreenId))
            {
                Debug.LogWarning("[ScreenManager] Attempted to register invalid or unassigned screen.");
                return;
            }

            if (_screens.ContainsKey(screen.ScreenId))
            {
                _screens[screen.ScreenId] = screen;
            }
            else
            {
                _screens.Add(screen.ScreenId, screen);
            }
        }

        /// <summary>
        /// Unregisters a screen from the manager.
        /// </summary>
        public void UnregisterScreen(string screenId)
        {
            if (!string.IsNullOrEmpty(screenId))
            {
                _screens.Remove(screenId);
            }
        }

        /// <summary>
        /// Shows the requested screen and hides the currently active one.
        /// </summary>
        public bool ShowScreen(string screenId, object args = null)
        {
            if (!_screens.TryGetValue(screenId, out IScreen targetScreen))
            {
                Debug.LogError($"[ScreenManager] Screen '{screenId}' not found in registry.");
                return false;
            }

            if (_activeScreen == targetScreen && targetScreen.IsVisible)
            {
                return true; // Already displayed
            }

            // Hide previous active screen
            if (_activeScreen != null && _activeScreen != targetScreen)
            {
                _activeScreen.Hide();
            }

            _activeScreen = targetScreen;
            _activeScreen.Show(args);

            OnScreenChanged?.Invoke(_activeScreen);
            return true;
        }

        /// <summary>
        /// Hides all registered screens.
        /// </summary>
        public void HideAllScreens()
        {
            foreach (var kvp in _screens)
            {
                kvp.Value.Hide();
            }
            _activeScreen = null;
        }

        /// <summary>
        /// Checks if a screen with the given ID is currently registered.
        /// </summary>
        public bool HasScreen(string screenId) => _screens.ContainsKey(screenId);

        #endregion

        #region Private Methods

        private void RegisterInitialScreens()
        {
            BaseScreen defaultScreen = null;

            for (int i = 0; i < _initialScreens.Count; i++)
            {
                var screen = _initialScreens[i];
                if (screen != null)
                {
                    screen.Initialize();
                    RegisterScreen(screen);

                    if (i == 0)
                    {
                        defaultScreen = screen;
                    }
                    else
                    {
                        screen.Hide();
                    }
                }
            }

            if (defaultScreen != null)
            {
                ShowScreen(defaultScreen.ScreenId);
            }
        }

        #endregion
    }
}
