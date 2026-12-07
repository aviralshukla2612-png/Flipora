package com.flipora.auth;

import android.app.Activity;
import android.os.CancellationSignal;
import androidx.annotation.NonNull;
import androidx.core.content.ContextCompat;
import androidx.credentials.Credential;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;
import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;

public final class FliporaGoogleSignInHelper {
    public interface GoogleSignInCallback {
        void onSuccess(String idToken, String email, String displayName, String givenName, String photoUrl);
        void onCancel();
        void onError(String message);
    }

    private FliporaGoogleSignInHelper() {}

    public static void signIn(final Activity activity, final String webClientId, final GoogleSignInCallback callback) {
        if (callback == null) {
            return;
        }
        if (activity == null) {
            callback.onError("Android activity unavailable.");
            return;
        }
        if (webClientId == null || webClientId.trim().isEmpty()) {
            callback.onError("Google OAuth Web Client ID is not configured.");
            return;
        }

        activity.runOnUiThread(() -> {
            try {
                CredentialManager credentialManager = CredentialManager.create(activity);
                GetSignInWithGoogleOption googleOption = new GetSignInWithGoogleOption.Builder(webClientId.trim())
                    .build();

                GetCredentialRequest request = new GetCredentialRequest.Builder()
                    .addCredentialOption(googleOption)
                    .build();

                credentialManager.getCredentialAsync(
                    activity,
                    request,
                    new CancellationSignal(),
                    ContextCompat.getMainExecutor(activity),
                    new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                        @Override
                        public void onResult(@NonNull GetCredentialResponse response) {
                            try {
                                Credential credential = response.getCredential();
                                if (credential instanceof CustomCredential &&
                                    GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL.equals(credential.getType())) {
                                    GoogleIdTokenCredential googleCred = GoogleIdTokenCredential.createFrom(credential.getData());
                                    callback.onSuccess(
                                        safe(googleCred.getIdToken()),
                                        safe(googleCred.getId()),
                                        safe(googleCred.getDisplayName()),
                                        safe(googleCred.getGivenName()),
                                        googleCred.getProfilePictureUri() != null ? googleCred.getProfilePictureUri().toString() : ""
                                    );
                                } else {
                                    callback.onError("Unexpected credential type: " + credential.getType());
                                }
                            } catch (Exception ex) {
                                callback.onError("Failed to parse Google credential: " + ex.getMessage());
                            }
                        }

                        @Override
                        public void onError(@NonNull GetCredentialException e) {
                            if (e instanceof GetCredentialCancellationException) {
                                callback.onCancel();
                            } else {
                                String detail = e.getMessage() != null ? e.getMessage() : "Google sign-in unavailable on this device.";
                                callback.onError(e.getType() + ": " + detail);
                            }
                        }
                    }
                );
            } catch (Exception ex) {
                callback.onError("Could not start Google Sign-In popup: " + ex.getMessage());
            }
        });
    }

    private static String safe(String s) {
        return s == null ? "" : s;
    }
}
