package gg.ezwall.unity;

import android.app.Activity;
import gg.ezwall.sdk.Ezwall;
import gg.ezwall.sdk.EzwallConfig;
import gg.ezwall.sdk.EzwallError;
import gg.ezwall.sdk.EzwallListener;
import gg.ezwall.sdk.EzwallOptions;
import gg.ezwall.sdk.EzwallView;
import java.util.Locale;

/**
 * Thin Java facade called by Unity C# via AndroidJavaClass.
 * Accepts non-null String parameters so Unity JNI overload resolution never fails on null values,
 * converts empty optional subIds to null, and runs SDK launches on the Android UI thread.
 */
public final class EzwallUnityBridge {
    private EzwallUnityBridge() {
    }

    public static void configure(String baseUrl, boolean collectGaid) {
        String effectiveUrl = (baseUrl == null || baseUrl.trim().isEmpty())
                ? EzwallConfig.DEFAULT_BASE_URL
                : baseUrl;
        Ezwall.configure(new EzwallConfig(effectiveUrl, collectGaid));
    }

    public static String getBaseUrl() {
        return Ezwall.getConfig().getBaseUrl();
    }

    public static boolean getCollectGaid() {
        return Ezwall.getConfig().getCollectGaid();
    }

    public static void showOfferwall(
            final Activity activity,
            final String placementId,
            final String externalUserId,
            final String viewName,
            final String subId1,
            final String subId2,
            final String subId3,
            final EzwallUnityCallback callback
    ) {
        if (activity == null) {
            if (callback != null) {
                callback.onError("INVALID_PARAMETERS", "Unity currentActivity is null.");
            }
            return;
        }
        final EzwallView view = parseView(viewName);
        final EzwallOptions options = new EzwallOptions(
                view,
                nonEmptyOrNull(subId1),
                nonEmptyOrNull(subId2),
                nonEmptyOrNull(subId3)
        );
        final EzwallListener listener = wrapCallback(callback);
        final String safePlacementId = placementId != null ? placementId : "";
        final String safeUserId = externalUserId != null ? externalUserId : "";

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                Ezwall.showOfferwall(activity, safePlacementId, safeUserId, options, listener);
            }
        });
    }

    public static void showOfferwallWithSessionUrl(
            final Activity activity,
            final String sessionUrl,
            final EzwallUnityCallback callback
    ) {
        if (activity == null) {
            if (callback != null) {
                callback.onError("INVALID_PARAMETERS", "Unity currentActivity is null.");
            }
            return;
        }
        final EzwallListener listener = wrapCallback(callback);
        final String safeSessionUrl = sessionUrl != null ? sessionUrl : "";

        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                Ezwall.showOfferwallWithSessionUrl(activity, safeSessionUrl, listener);
            }
        });
    }

    static EzwallView parseView(String viewName) {
        if (viewName == null) {
            return EzwallView.ALL;
        }
        String normalized = viewName.trim().toUpperCase(Locale.US);
        if ("OFFERS".equals(normalized)) {
            return EzwallView.OFFERS;
        }
        if ("SURVEYS".equals(normalized)) {
            return EzwallView.SURVEYS;
        }
        return EzwallView.ALL;
    }

    static String nonEmptyOrNull(String value) {
        return (value == null || value.isEmpty()) ? null : value;
    }

    private static EzwallListener wrapCallback(final EzwallUnityCallback callback) {
        if (callback == null) {
            return null;
        }
        return new EzwallListener() {
            @Override
            public void onOpened() {
                callback.onOpened();
            }

            @Override
            public void onClosed() {
                callback.onClosed();
            }

            @Override
            public void onError(EzwallError error) {
                String code = (error != null && error.getCode() != null)
                        ? error.getCode().name()
                        : "UNKNOWN";
                String message = (error != null && error.getMessage() != null)
                        ? error.getMessage()
                        : "Unknown Ezwall SDK error.";
                callback.onError(code, message);
            }
        };
    }
}
