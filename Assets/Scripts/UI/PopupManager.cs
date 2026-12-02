#pragma warning disable 0649
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Flipora.UI.Theme;

namespace Flipora.UI
{
    /// <summary>
    /// Layered modal popup manager with dimming scrim, stack tracking,
    /// and tap-outside / hardware-back dismiss handling.
    /// </summary>
    public class PopupManager : MonoBehaviour
    {
        private static PopupManager s_instance;

        [Header("Layer Containers")]
        [Tooltip("Parent transform for spawned popups.")]
        [SerializeField] private Transform _popupRoot;

        [Tooltip("Full-screen Image used as the modal dimming scrim.")]
        [SerializeField] private Image _scrimImage;

        [Tooltip("Button on the scrim to capture background taps.")]
        [SerializeField] private Button _scrimButton;

        [Header("Pre-registered Popups")]
        [Tooltip("Pre-instantiated popups present in the scene.")]
        [SerializeField] private List<BasePopup> _registeredPopups = new List<BasePopup>();

        private readonly Dictionary<string, BasePopup> _popupRegistry = new Dictionary<string, BasePopup>();
        private readonly List<BasePopup> _activePopupStack = new List<BasePopup>();

        #region Events

        public static event Action<BasePopup> OnPopupOpened;
        public static event Action<BasePopup> OnPopupClosed;

        #endregion

        #region Properties

        public static PopupManager Instance => s_instance;
        public Transform PopupRoot => _popupRoot != null ? _popupRoot : transform;
        public bool HasActivePopups => _activePopupStack.Count > 0;
        public int ActivePopupCount => _activePopupStack.Count;
        public BasePopup TopPopup => _activePopupStack.Count > 0 ? _activePopupStack[_activePopupStack.Count - 1] : null;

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

            InitializeRegistry();
            SetupScrim();
            UpdateScrimState();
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
        /// Registers a popup with the manager.
        /// </summary>
        public void RegisterPopup(BasePopup popup)
        {
            if (popup == null || string.IsNullOrEmpty(popup.PopupId)) return;

            if (_popupRegistry.ContainsKey(popup.PopupId))
            {
                _popupRegistry[popup.PopupId] = popup;
            }
            else
            {
                _popupRegistry.Add(popup.PopupId, popup);
            }
        }

        /// <summary>
        /// Opens a registered popup by ID with optional arguments and result callback.
        /// Prevents opening duplicate instances of an already active popup.
        /// </summary>
        public bool OpenPopup(string popupId, object args = null, Action<object> onResult = null)
        {
            if (!_popupRegistry.TryGetValue(popupId, out BasePopup popup))
            {
                Debug.LogError($"[PopupManager] Popup '{popupId}' is not registered.");
                return false;
            }

            if (_activePopupStack.Contains(popup))
            {
                Debug.LogWarning($"[PopupManager] Popup '{popupId}' is already open.");
                return false;
            }

            if (popup.transform.parent != PopupRoot)
            {
                popup.transform.SetParent(PopupRoot, false);
            }

            popup.OnPopupClosed -= HandlePopupSelfClosed;
            popup.OnPopupClosed += HandlePopupSelfClosed;

            _activePopupStack.Add(popup);
            popup.Show(args, (result) =>
            {
                onResult?.Invoke(result);
            });

            UpdateScrimState();
            OnPopupOpened?.Invoke(popup);
            return true;
        }

        private void HandlePopupSelfClosed(BasePopup popup, object result)
        {
            if (popup == null) return;
            if (_activePopupStack.Remove(popup))
            {
                UpdateScrimState();
                OnPopupClosed?.Invoke(popup);
            }
        }

        /// <summary>
        /// Closes an open popup by ID with an optional return value.
        /// </summary>
        public bool ClosePopup(string popupId, object result = null)
        {
            for (int i = _activePopupStack.Count - 1; i >= 0; i--)
            {
                if (_activePopupStack[i].PopupId == popupId)
                {
                    BasePopup popup = _activePopupStack[i];
                    _activePopupStack.RemoveAt(i);
                    popup.Close(result);

                    UpdateScrimState();
                    OnPopupClosed?.Invoke(popup);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Dismisses the top-most popup on the stack if configured to close on back/scrim.
        /// </summary>
        public bool DismissTopPopup()
        {
            if (!HasActivePopups) return false;

            BasePopup top = TopPopup;
            if (top != null && top.CloseOnBack)
            {
                return ClosePopup(top.PopupId);
            }

            return false;
        }

        /// <summary>
        /// Closes all active popups.
        /// </summary>
        public void CloseAllPopups()
        {
            for (int i = _activePopupStack.Count - 1; i >= 0; i--)
            {
                BasePopup popup = _activePopupStack[i];
                popup.Close(null);
                OnPopupClosed?.Invoke(popup);
            }

            _activePopupStack.Clear();
            UpdateScrimState();
        }

        #endregion

        #region Private Methods

        private void InitializeRegistry()
        {
            foreach (var popup in _registeredPopups)
            {
                if (popup != null)
                {
                    popup.Initialize();
                    RegisterPopup(popup);
                    if (popup.IsVisible)
                    {
                        popup.Close();
                    }
                }
            }
        }

        private void SetupScrim()
        {
            if (_scrimImage != null)
            {
                // Ensure approved FLIPORA scrim color (#000000B2)
                _scrimImage.color = UIThemeManager.ActivePalette.Scrim;
            }

            if (_scrimButton != null)
            {
                _scrimButton.onClick.RemoveAllListeners();
                _scrimButton.onClick.AddListener(HandleScrimTapped);
            }
        }

        private void HandleScrimTapped()
        {
            if (!HasActivePopups) return;

            BasePopup top = TopPopup;
            if (top != null && top.CloseOnScrimTap)
            {
                ClosePopup(top.PopupId);
            }
        }

        private void UpdateScrimState()
        {
            bool hasPopups = HasActivePopups;

            if (_scrimImage != null)
            {
                _scrimImage.gameObject.SetActive(hasPopups);

                if (hasPopups && _popupRoot != null)
                {
                    // Ensure scrim sits right behind the top popup
                    BasePopup top = TopPopup;
                    if (top != null)
                    {
                        int topIndex = top.transform.GetSiblingIndex();
                        _scrimImage.transform.SetSiblingIndex(Mathf.Max(0, topIndex - 1));
                    }
                }
            }
        }

        #endregion
    }
}
