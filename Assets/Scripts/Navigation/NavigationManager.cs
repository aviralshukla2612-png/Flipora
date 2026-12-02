#pragma warning disable 0649
using System;
using System.Collections.Generic;
using UnityEngine;
using Flipora.UI;
#if ENABLE_INPUT_SYSTEM || !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Flipora.Navigation
{
    /// <summary>
    /// Manages the navigation history stack, back-button routing,
    /// and screen switching commands. Decoupled from UI view implementations.
    /// </summary>
    public class NavigationManager : MonoBehaviour
    {
        private static NavigationManager s_instance;

        [Header("Back Button Settings")]
        [Tooltip("Enable intercepting Android hardware back button / Escape key.")]
        [SerializeField] private bool _handleBackButton = true;

        private readonly Stack<string> _historyStack = new Stack<string>();
        private string _currentScreenId;
        private bool _isNavigating = false;

        #region Events

        public static event Action<string, string> OnNavigated; // (toScreen, fromScreen)
        public static event Action<string> OnNavigatedBack;      // (currentScreen)

        #endregion

        #region Properties

        public static NavigationManager Instance => s_instance;
        public string CurrentScreenId => _currentScreenId;
        public int HistoryCount => _historyStack.Count;
        public bool CanGoBack => _historyStack.Count > 0;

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
        }

        private void Update()
        {
            if (_handleBackButton && CheckBackButtonPressed())
            {
                HandleBackInput();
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
        /// Navigates to a new screen, pushing the current screen onto the history stack.
        /// </summary>
        public bool NavigateTo(string screenId, object args = null)
        {
            if (string.IsNullOrEmpty(screenId) || screenId == _currentScreenId || _isNavigating)
            {
                return false;
            }

            _isNavigating = true;
            string previousScreen = _currentScreenId;

            if (!string.IsNullOrEmpty(previousScreen))
            {
                _historyStack.Push(previousScreen);
            }

            bool success = ShowScreen(screenId, args);
            if (success)
            {
                _currentScreenId = screenId;
                OnNavigated?.Invoke(screenId, previousScreen);
            }
            else if (!string.IsNullOrEmpty(previousScreen))
            {
                _historyStack.Pop(); // Revert stack if display failed
            }

            _isNavigating = false;
            return success;
        }

        /// <summary>
        /// Navigates to a new screen, replacing the current screen in history.
        /// </summary>
        public bool Replace(string screenId, object args = null)
        {
            if (string.IsNullOrEmpty(screenId) || _isNavigating)
            {
                return false;
            }

            _isNavigating = true;
            string previousScreen = _currentScreenId;

            bool success = ShowScreen(screenId, args);
            if (success)
            {
                _currentScreenId = screenId;
                OnNavigated?.Invoke(screenId, previousScreen);
            }

            _isNavigating = false;
            return success;
        }

        /// <summary>
        /// Navigates back to the previous screen in the navigation stack.
        /// </summary>
        public bool NavigateBack()
        {
            if (!CanGoBack || _isNavigating)
            {
                return false;
            }

            _isNavigating = true;
            string previousScreenId = _historyStack.Pop();

            bool success = ShowScreen(previousScreenId, null);
            if (success)
            {
                _currentScreenId = previousScreenId;
                OnNavigatedBack?.Invoke(_currentScreenId);
            }
            else
            {
                _historyStack.Push(previousScreenId); // Revert if failed
            }

            _isNavigating = false;
            return success;
        }

        /// <summary>
        /// Clears all navigation history.
        /// </summary>
        public void ClearHistory()
        {
            _historyStack.Clear();
        }

        #endregion

        #region Private Methods

        private bool CheckBackButtonPressed()
        {
#if ENABLE_INPUT_SYSTEM || !ENABLE_LEGACY_INPUT_MANAGER
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.Escape))
            {
                return true;
            }
#endif
            return false;
        }

        private void HandleBackInput()
        {
            // If PopupManager has active popups, let the top popup close first
            if (PopupManager.Instance != null && PopupManager.Instance.HasActivePopups)
            {
                PopupManager.Instance.DismissTopPopup();
                return;
            }

            // Otherwise, navigate back in the screen stack
            if (CanGoBack)
            {
                NavigateBack();
            }
        }

        private bool ShowScreen(string screenId, object args)
        {
            if (ScreenManager.Instance != null)
            {
                return ScreenManager.Instance.ShowScreen(screenId, args);
            }

            Debug.LogWarning($"[NavigationManager] No ScreenManager found in scene to display screen '{screenId}'.");
            return false;
        }

        #endregion
    }
}
