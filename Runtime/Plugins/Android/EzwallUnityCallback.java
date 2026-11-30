package gg.ezwall.unity;

/**
 * Flat callback interface invoked from Android and implemented via Unity AndroidJavaProxy.
 * Keeping parameters as plain Strings avoids JNI object unpacking issues under R8/ProGuard.
 */
public interface EzwallUnityCallback {
    void onOpened();
    void onClosed();
    void onError(String code, String message);
}
