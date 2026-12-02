#pragma warning disable 0649
using System;
using UnityEngine;

namespace Flipora.UI
{
    /// <summary>
    /// Base class for all modal popups and dialogs in FLIPORA.
    /// Manages popup lifecycle, result callbacks, and dimming scrim options.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class BasePopup : MonoBehaviour, IPopup
    {
        [Header("Popup Configuration")]
        [Tooltip("Unique popup identifier from PopupIds.")]
        [SerializeField] private string _popupId;

        [Tooltip("Whether tapping the dimmed background scrim closes this popup.")]
        [SerializeField] private bool _closeOnScrimTap = true;

        [Tooltip("Whether the Android hardware back button / Escape key dismisses this popup.")]
        [SerializeField] private bool _closeOnBack = true;

        private CanvasGroup _canvasGroup;
        private Action<object> _onResultCallback;
        private bool _isInitialized = false;

        public string PopupId => _popupId;
        public bool IsVisible => _canvasGroup != null && _canvasGroup.alpha > 0.01f && gameObject.activeSelf;
        public bool CloseOnScrimTap => _closeOnScrimTap;
        public bool CloseOnBack => _closeOnBack;

        #region Events

        public event Action<BasePopup> OnPopupOpened;
        public event Action<BasePopup, object> OnPopupClosed;

        #endregion

        #region Unity Lifecycle

        protected virtual void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            Initialize();
        }

        #endregion

        #region IPopup Implementation

        public virtual void Initialize()
        {
            if (_isInitialized) return;
            _isInitialized = true;
            OnInitialize();
        }

        public virtual void Show(object args = null, Action<object> onResult = null)
        {
            Initialize();
            _onResultCallback = onResult;

            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.blocksRaycasts = true;
                _canvasGroup.interactable = true;
            }

            OnShow(args);
            OnPopupOpened?.Invoke(this);
        }

        public virtual void Close(object result = null)
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.blocksRaycasts = false;
                _canvasGroup.interactable = false;
            }

            gameObject.SetActive(false);
            OnClose(result);

            _onResultCallback?.Invoke(result);
            _onResultCallback = null;

            OnPopupClosed?.Invoke(this, result);
        }

        /// <summary>
        /// Safely closes through PopupManager when managed on the stack, or directly otherwise.
        /// Ensures ModalScrim never stays stuck active.
        /// </summary>
        protected void CloseThisPopup(object result = null)
        {
            if (PopupManager.Instance != null && !string.IsNullOrEmpty(PopupId))
            {
                if (PopupManager.Instance.ClosePopup(PopupId, result))
                {
                    return;
                }
            }

            Close(result);
        }

        #endregion

        #region Virtual Lifecycle Hooks

        protected virtual void OnInitialize() { }
        protected virtual void OnShow(object args) { }
        protected virtual void OnClose(object result) { }

        #endregion
    }
}
