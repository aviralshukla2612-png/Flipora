using System;
using UnityEngine;

namespace Flipora.UI.Theme
{
    /// <summary>
    /// Central manager for accessing and broadcasting the active FLIPORA UI theme.
    /// Avoids rigid singleton enforcement by providing safe programmatic fallbacks
    /// so components function reliably in editor, unit tests, and across scenes.
    /// </summary>
    [ExecuteAlways]
    public class UIThemeManager : MonoBehaviour
    {
        [Header("Configuration")]
        [Tooltip("Active color palette asset. If left empty, default FLIPORA palette is used.")]
        [SerializeField] private FliporaPalette _palette;

        // Static active instance in the loaded scene (if present)
        private static UIThemeManager s_instance;

        // In-memory default palette fallback to guarantee zero NullReferenceExceptions
        private static FliporaPalette s_defaultFallback;

        /// <summary>
        /// Event fired whenever the active palette is updated or assigned.
        /// </summary>
        public static event Action<FliporaPalette> OnThemeChanged;

        /// <summary>
        /// Retrieves the currently active palette.
        /// Fallback to in-memory default if no asset or scene instance is assigned.
        /// </summary>
        public static FliporaPalette ActivePalette
        {
            get
            {
                if (s_instance != null && s_instance._palette != null)
                {
                    return s_instance._palette;
                }

                if (s_defaultFallback == null)
                {
                    s_defaultFallback = FliporaPalette.CreateDefault();
                }

                return s_defaultFallback;
            }
        }

        #region Unity Lifecycle

        private void OnEnable()
        {
            if (s_instance == null || s_instance == this)
            {
                s_instance = this;
            }

            NotifyThemeChanged();
        }

        private void OnDisable()
        {
            if (s_instance == this)
            {
                s_instance = null;
            }
        }

        private void OnValidate()
        {
            if (_palette != null)
            {
                NotifyThemeChanged();
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Assigns a new palette at runtime and notifies all registered UI components.
        /// </summary>
        public void SetPalette(FliporaPalette newPalette)
        {
            if (newPalette == null) return;
            _palette = newPalette;
            NotifyThemeChanged();
        }

        /// <summary>
        /// Convenience method for querying a semantic color from the active theme.
        /// </summary>
        public static Color GetColor(SemanticColor role)
        {
            return ActivePalette.GetColor(role);
        }

        /// <summary>
        /// Convenience method for querying card suit/gameplay colors from the active theme.
        /// </summary>
        public static Color GetCardColor(CardColorType type)
        {
            return ActivePalette.GetCardColor(type);
        }

        #endregion

        #region Private Methods

        private static void NotifyThemeChanged()
        {
            OnThemeChanged?.Invoke(ActivePalette);
        }

        #endregion
    }
}
