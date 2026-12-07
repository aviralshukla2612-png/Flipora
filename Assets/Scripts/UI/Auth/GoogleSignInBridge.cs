using System;
using System.Collections.Concurrent;
using System.Text;
using UnityEngine;

namespace Flipora.UI.Auth
{
    public struct GoogleAccountResult
    {
        public string UserId;
        public string Email;
        public string DisplayName;
        public string GivenName;
        public string IdToken;
        public string PhotoUrl;
    }

    /// <summary>
    /// Bridges Unity to Android Credential Manager (GetSignInWithGoogleOption) so tapping
    /// "Continue with Google" opens Google's native in-app bottom-sheet popup with zero external browser redirect.
    /// </summary>
    public class GoogleSignInBridge : MonoBehaviour
    {
        // Set from Google Cloud Console -> Clients -> FLIPORA Web Client (.apps.googleusercontent.com)
        public const string WebClientId = "465540094761-agsaqbuak2ido5vln4acb9tj3q5v9tsl.apps.googleusercontent.com";

        private static GoogleSignInBridge _instance;
        private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();
        private bool _inFlight;

        public static bool IsConfigured => !string.IsNullOrWhiteSpace(WebClientId);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
        }

        public static GoogleSignInBridge Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<GoogleSignInBridge>();
                    if (_instance == null)
                    {
                        var go = new GameObject("[GoogleSignInBridge]");
                        _instance = go.AddComponent<GoogleSignInBridge>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            while (_mainThreadQueue.TryDequeue(out Action act))
            {
                try { act?.Invoke(); }
                catch (Exception ex) { Debug.LogWarning($"[GoogleSignInBridge] Callback error: {ex.Message}"); }
            }
        }

        public void SignIn(Action<GoogleAccountResult> onSuccess, Action onCancel, Action<string> onError)
        {
            if (_inFlight) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!IsConfigured)
            {
                onError?.Invoke("Google Sign-In Web Client ID is not configured in this build.");
                return;
            }

            _inFlight = true;
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var helper = new AndroidJavaClass("com.flipora.auth.FliporaGoogleSignInHelper"))
                {
                    var proxy = new CallbackProxy(
                        result =>
                        {
                            _mainThreadQueue.Enqueue(() =>
                            {
                                _inFlight = false;
                                onSuccess?.Invoke(result);
                            });
                        },
                        () =>
                        {
                            _mainThreadQueue.Enqueue(() =>
                            {
                                _inFlight = false;
                                onCancel?.Invoke();
                            });
                        },
                        err =>
                        {
                            _mainThreadQueue.Enqueue(() =>
                            {
                                _inFlight = false;
                                onError?.Invoke(err);
                            });
                        });

                    helper.CallStatic("signIn", activity, WebClientId, proxy);
                }
            }
            catch (Exception ex)
            {
                _inFlight = false;
                onError?.Invoke($"Native Google Sign-In unavailable: {ex.Message}");
            }
#else
            onError?.Invoke("Google Sign-In popup runs on Android builds. Use Play as Guest in Editor.");
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private sealed class CallbackProxy : AndroidJavaProxy
        {
            private readonly Action<GoogleAccountResult> _onSuccess;
            private readonly Action _onCancel;
            private readonly Action<string> _onError;

            public CallbackProxy(Action<GoogleAccountResult> onSuccess, Action onCancel, Action<string> onError)
                : base("com.flipora.auth.FliporaGoogleSignInHelper$GoogleSignInCallback")
            {
                _onSuccess = onSuccess;
                _onCancel = onCancel;
                _onError = onError;
            }

            public void onSuccess(string idToken, string email, string displayName, string givenName, string photoUrl)
            {
                JwtPayload claims = ParseJwtPayload(idToken);
                string resolvedEmail = !string.IsNullOrWhiteSpace(email) ? email : claims.email;
                string resolvedName = !string.IsNullOrWhiteSpace(displayName)
                    ? displayName
                    : (!string.IsNullOrWhiteSpace(claims.name) ? claims.name : givenName);
                if (string.IsNullOrWhiteSpace(resolvedName) && !string.IsNullOrWhiteSpace(resolvedEmail))
                {
                    resolvedName = resolvedEmail.Split('@')[0];
                }

                _onSuccess?.Invoke(new GoogleAccountResult
                {
                    UserId = claims.sub ?? string.Empty,
                    Email = resolvedEmail ?? string.Empty,
                    DisplayName = resolvedName ?? "Player",
                    GivenName = givenName ?? string.Empty,
                    IdToken = idToken ?? string.Empty,
                    PhotoUrl = photoUrl ?? string.Empty
                });
            }

            public void onCancel()
            {
                _onCancel?.Invoke();
            }

            public void onError(string message)
            {
                _onError?.Invoke(string.IsNullOrWhiteSpace(message) ? "Google sign-in failed." : message);
            }
        }
#endif

        [Serializable]
        private class JwtPayload
        {
            public string sub;
            public string email;
            public string name;
        }

        private static JwtPayload ParseJwtPayload(string jwt)
        {
            try
            {
                if (string.IsNullOrEmpty(jwt)) return new JwtPayload();
                string[] parts = jwt.Split('.');
                if (parts.Length < 2) return new JwtPayload();
                string b64 = parts[1].Replace('-', '+').Replace('_', '/');
                switch (b64.Length % 4)
                {
                    case 2: b64 += "=="; break;
                    case 3: b64 += "="; break;
                }
                byte[] bytes = Convert.FromBase64String(b64);
                string json = Encoding.UTF8.GetString(bytes);
                return JsonUtility.FromJson<JwtPayload>(json) ?? new JwtPayload();
            }
            catch
            {
                return new JwtPayload();
            }
        }
    }
}
