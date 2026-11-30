package gg.ezwall.unity;

import gg.ezwall.sdk.EzwallView;
import java.util.concurrent.atomic.AtomicReference;

/**
 * Verifies EzwallUnityBridge compiles and runs against the real gg.ezwall.sdk:1.0.0 bytecode.
 */
public final class JavaBridgeTest {
    private static void check(boolean condition, String msg) {
        if (!condition) {
            throw new AssertionError("FAILED: " + msg);
        }
    }

    public static void main(String[] args) {
        EzwallUnityBridge.configure("https://dev.ezwall.org/", false);
        check("https://dev.ezwall.org".equals(EzwallUnityBridge.getBaseUrl()), "baseUrl normalized via Ezwall.configure");
        check(!EzwallUnityBridge.getCollectGaid(), "collectGaid propagated via Ezwall.configure");

        // Reset to default when blank passed.
        EzwallUnityBridge.configure("   ", true);
        check("https://ezwall.org".equals(EzwallUnityBridge.getBaseUrl()), "blank falls back to default baseUrl");
        check(EzwallUnityBridge.getCollectGaid(), "collectGaid true restored");

        check(EzwallUnityBridge.parseView("ALL") == EzwallView.ALL, "parseView ALL");
        check(EzwallUnityBridge.parseView("offers") == EzwallView.OFFERS, "parseView offers");
        check(EzwallUnityBridge.parseView("SURVEYS") == EzwallView.SURVEYS, "parseView SURVEYS");
        check(EzwallUnityBridge.parseView(null) == EzwallView.ALL, "parseView null -> ALL");

        check(EzwallUnityBridge.nonEmptyOrNull("") == null, "empty subId becomes null");
        check(EzwallUnityBridge.nonEmptyOrNull(null) == null, "null subId stays null");
        check("shop".equals(EzwallUnityBridge.nonEmptyOrNull("shop")), "non-empty subId preserved");

        final AtomicReference<String> errCode = new AtomicReference<>();
        EzwallUnityBridge.showOfferwall(null, "11111111-1111-4111-8111-111111111111", "u1", "ALL", "", "", "",
                new EzwallUnityCallback() {
                    @Override public void onOpened() {}
                    @Override public void onClosed() {}
                    @Override public void onError(String code, String message) { errCode.set(code); }
                });
        check("INVALID_PARAMETERS".equals(errCode.get()), "null activity reports INVALID_PARAMETERS");

        errCode.set(null);
        EzwallUnityBridge.showOfferwallWithSessionUrl(null, "https://ezwall.org/wall/11111111-1111-4111-8111-111111111111#s=x",
                new EzwallUnityCallback() {
                    @Override public void onOpened() {}
                    @Override public void onClosed() {}
                    @Override public void onError(String code, String message) { errCode.set(code); }
                });
        check("INVALID_PARAMETERS".equals(errCode.get()), "null activity session launch reports INVALID_PARAMETERS");

        System.out.println("PASS: JavaBridgeTest passed against real gg.ezwall.sdk 1.0.0.");
    }
}
