using UnityEngine;

namespace Flipora.UI
{
    /// <summary>
    /// Adjusts the RectTransform anchors to respect device safe areas
    /// (display cutouts, notches, iPhone Dynamic Island, and home indicator bar).
    /// Attach to container panels whose content must stay inside safe bounds.
    /// Outer background graphics should remain outside to bleed to screen edges.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public class SafeAreaController : MonoBehaviour
    {
        [Header("Edge Inset Constraints")]
        [Tooltip("Apply safe area inset to the top edge (notches, cutouts, Dynamic Island).")]
        [SerializeField] private bool _applyTop = true;

        [Tooltip("Apply safe area inset to the bottom edge (gesture home indicator bar).")]
        [SerializeField] private bool _applyBottom = true;

        [Tooltip("Apply safe area inset to the left edge.")]
        [SerializeField] private bool _applyLeft = true;

        [Tooltip("Apply safe area inset to the right edge.")]
        [SerializeField] private bool _applyRight = true;

        private RectTransform _rectTransform;
        private Rect _lastSafeArea = Rect.zero;
        private Vector2Int _lastScreenSize = Vector2Int.zero;

        #region Properties

        public bool ApplyTop
        {
            get => _applyTop;
            set { _applyTop = value; Refresh(true); }
        }

        public bool ApplyBottom
        {
            get => _applyBottom;
            set { _applyBottom = value; Refresh(true); }
        }

        public bool ApplyLeft
        {
            get => _applyLeft;
            set { _applyLeft = value; Refresh(true); }
        }

        public bool ApplyRight
        {
            get => _applyRight;
            set { _applyRight = value; Refresh(true); }
        }

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            Refresh(true);
        }

        private void OnEnable()
        {
            Refresh(true);
        }

        private void Update()
        {
            // Zero allocations: check if safe area or screen resolution changed at runtime
            Rect currentSafeArea = Screen.safeArea;
            Vector2Int currentScreenSize = new Vector2Int(Screen.width, Screen.height);

            if (currentSafeArea != _lastSafeArea || currentScreenSize != _lastScreenSize)
            {
                Refresh(false);
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }
            Refresh(true);
        }
#endif

        #endregion

        #region Public Methods

        /// <summary>
        /// Manually triggers safe area recalculation.
        /// </summary>
        /// <param name="force">Whether to reapply even if safe area has not changed.</param>
        public void Refresh(bool force = false)
        {
            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
                if (_rectTransform == null) return;
            }

            Rect safeArea = Screen.safeArea;
            int screenWidth = Screen.width;
            int screenHeight = Screen.height;

            if (screenWidth <= 0 || screenHeight <= 0) return;

            if (!force && safeArea == _lastSafeArea && screenWidth == _lastScreenSize.x && screenHeight == _lastScreenSize.y)
            {
                return;
            }

            _lastSafeArea = safeArea;
            _lastScreenSize = new Vector2Int(screenWidth, screenHeight);

            ApplySafeArea(safeArea, screenWidth, screenHeight);
        }

        #endregion

        #region Private Methods

        private void ApplySafeArea(Rect safeArea, int screenWidth, int screenHeight)
        {
            // Normalize safe area coordinates (0.0 to 1.0)
            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x /= screenWidth;
            anchorMin.y /= screenHeight;
            anchorMax.x /= screenWidth;
            anchorMax.y /= screenHeight;

            // Selectively constrain edges according to configuration
            Vector2 currentAnchorMin = _rectTransform.anchorMin;
            Vector2 currentAnchorMax = _rectTransform.anchorMax;

            if (_applyLeft) currentAnchorMin.x = anchorMin.x;
            if (_applyBottom) currentAnchorMin.y = anchorMin.y;
            if (_applyRight) currentAnchorMax.x = anchorMax.x;
            if (_applyTop) currentAnchorMax.y = anchorMax.y;

            _rectTransform.anchorMin = currentAnchorMin;
            _rectTransform.anchorMax = currentAnchorMax;

            // Zero out offsets so rect transform precisely follows anchors
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }

        #endregion
    }
}
