namespace Flipora.UI
{
    /// <summary>
    /// Contract implemented by all full-screen views in FLIPORA.
    /// </summary>
    public interface IScreen
    {
        string ScreenId { get; }
        bool IsVisible { get; }

        void Initialize();
        void Show(object args = null);
        void Hide();
    }
}
