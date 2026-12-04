using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Flipora.EditorTools
{
    /// <summary>
    /// Configures Google Play Store Android build settings (.aab bundle, public native debug symbols,
    /// R8 release minification, and custom release keystore wiring) and provides a 1-click AAB menu.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayStoreBuildHelper
    {
        private const string PrefAppliedAabDefaults = "Flipora_PlayStore_AabConfigured_V1";
        private const string ReleaseKeystoreRelPath = "Keystore/flipora-release.jks";
        private const string ReleaseKeyAlias = "flipora_release";

        static PlayStoreBuildHelper()
        {
            EditorApplication.delayCall += EnsureInitialPlayStoreDefaults;
        }

        private static void EnsureInitialPlayStoreDefaults()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorPrefs.GetBool(PrefAppliedAabDefaults, false))
            {
                return;
            }
            EditorPrefs.SetBool(PrefAppliedAabDefaults, true);
            ApplyPlayStoreSettings(logResult: false);
        }

        [MenuItem("FLIPORA/Release/Configure Play Store Settings (.aab + Symbols)")]
        public static void ConfigurePlayStoreSettingsMenu()
        {
            ApplyPlayStoreSettings(logResult: true);
        }

        public static void ApplyPlayStoreSettings(bool logResult)
        {
            EditorUserBuildSettings.buildAppBundle = true;
#pragma warning disable 0618
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public;
#pragma warning restore 0618
            PlayerSettings.Android.minifyRelease = true;

            if (File.Exists(ReleaseKeystoreRelPath))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ReleaseKeystoreRelPath;
                PlayerSettings.Android.keyaliasName = ReleaseKeyAlias;
            }

            if (logResult)
            {
#pragma warning disable 0618
                var symbolsMode = EditorUserBuildSettings.androidCreateSymbols;
#pragma warning restore 0618
                Debug.Log(
                    "[PlayStoreBuildHelper] Applied Play Store defaults: " +
                    $"buildAppBundle={EditorUserBuildSettings.buildAppBundle}, " +
                    $"debugSymbols={symbolsMode}, " +
                    $"minifyRelease={PlayerSettings.Android.minifyRelease}, " +
                    $"keystore={PlayerSettings.Android.keystoreName}.");
            }
        }

        [MenuItem("FLIPORA/Release/Build Play Store AAB")]
        public static void BuildPlayStoreAab()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[PlayStoreBuildHelper] Exit Play Mode before building Play Store AAB.");
                return;
            }

            ApplyPlayStoreSettings(logResult: true);

            if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass))
            {
                string envStorePass = Environment.GetEnvironmentVariable("FLIPORA_KEYSTORE_PASS");
                if (!string.IsNullOrEmpty(envStorePass)) PlayerSettings.Android.keystorePass = envStorePass;
            }
            if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            {
                string envAliasPass = Environment.GetEnvironmentVariable("FLIPORA_KEYALIAS_PASS")
                    ?? Environment.GetEnvironmentVariable("FLIPORA_KEYSTORE_PASS");
                if (!string.IsNullOrEmpty(envAliasPass)) PlayerSettings.Android.keyaliasPass = envAliasPass;
            }

            if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) ||
                string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            {
                Debug.LogError(
                    "[PlayStoreBuildHelper] Enter your Keystore & Key Alias passwords in " +
                    "Project Settings -> Player -> Publishing Settings before building a signed Play Store AAB.");
                return;
            }

            string[] scenes =
            {
                "Assets/Scenes/00_Boot.unity",
                "Assets/Scenes/01_Auth.unity",
                "Assets/Scenes/02_MainMenu.unity",
                "Assets/Scenes/03_Gameplay.unity"
            };

            Directory.CreateDirectory("Builds");
            string outputPath = "Builds/Flipora_PlayStore.aab";

            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[PlayStoreBuildHelper] AAB build succeeded: {outputPath} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
            }
            else
            {
                Debug.LogError($"[PlayStoreBuildHelper] AAB build failed: {report.summary.result} ({report.summary.totalErrors} error(s))");
            }
        }
    }
}
