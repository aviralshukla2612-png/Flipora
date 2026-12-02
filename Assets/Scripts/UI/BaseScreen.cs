#pragma warning disable 0649
using System;
using UnityEngine;

namespace Flipora.UI
{
    /// <summary>
    /// Base class for all UI screens.
    /// Handles canvas group transitions, raycast blocking, and lifecycle events.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class BaseScreen : MonoBehaviour, IScreen
    {
        [Header("Screen Configuration")]
        [Tooltip("Unique screen identifier used for navigation routing.")]
        [SerializeField] private string _screenId;

        private CanvasGroup _canvasGroup;
        private bool _isInitialized = false;

        public string ScreenId => string.IsNullOrEmpty(_screenId) ? gameObject.name : _screenId;
        public bool IsVisible => _canvasGroup != null && _canvasGroup.alpha > 0.01f && gameObject.activeSelf;
        protected CanvasGroup CanvasGroup => _canvasGroup;

        #region Events

        public event Action<BaseScreen> OnShown;
        public event Action<BaseScreen> OnHidden;

        #endregion

        #region Unity Lifecycle

        protected virtual void Awake()
        {
            if (string.IsNullOrEmpty(_screenId)) _screenId = gameObject.name;
            _canvasGroup = GetComponent<CanvasGroup>();
            Initialize();
        }

        #endregion

        #region IScreen Implementation

        public virtual void Initialize()
        {
            if (_isInitialized) return;
            _isInitialized = true;
            OnInitialize();
        }

        public virtual void Show(object args = null)
        {
            Initialize();
            gameObject.SetActive(true);

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.blocksRaycasts = true;
                _canvasGroup.interactable = true;
            }

            OnShow(args);
            OnShown?.Invoke(this);
        }

        public virtual void Hide()
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.blocksRaycasts = false;
                _canvasGroup.interactable = false;
            }

            gameObject.SetActive(false);
            OnHide();
            OnHidden?.Invoke(this);
        }

        #endregion

        #region Virtual Lifecycle Hooks

        protected virtual void OnInitialize() { }
        protected virtual void OnShow(object args) { }
        protected virtual void OnHide() { }

        #endregion
    }
}
