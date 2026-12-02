namespace Flipora.Core
{
    /// <summary>
    /// Centralized registry of scene names used across FLIPORA.
    /// Synchronized with project build settings.
    /// </summary>
    public static class SceneNames
    {
        public const string Boot = "00_Boot";
        public const string Auth = "01_Auth";
        public const string MainMenu = "02_MainMenu";
        public const string Gameplay = "03_Gameplay";

        /// <summary>
        /// Validates whether a given scene name is a recognized FLIPORA scene.
        /// </summary>
        public static bool IsValidScene(string sceneName)
        {
            return sceneName switch
            {
                Boot => true,
                Auth => true,
                MainMenu => true,
                Gameplay => true,
                _ => false
            };
        }
    }
}
