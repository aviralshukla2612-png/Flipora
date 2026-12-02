using System;

namespace Flipora.UI
{
    /// <summary>
    /// Contract implemented by modal popup dialogs.
    /// </summary>
    public interface IPopup
    {
        string PopupId { get; }
        bool IsVisible { get; }
        bool CloseOnScrimTap { get; }
        bool CloseOnBack { get; }

        void Show(object args = null, Action<object> onResult = null);
        void Close(object result = null);
    }
}
