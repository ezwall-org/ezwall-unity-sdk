using System;
using UnityEngine;

namespace EzwallSdk.Internal
{
    internal sealed class UnityAndroidEzwallBridge : IEzwallNativeBridge
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private const string UnityPlayerClass = "com.unity3d.player.UnityPlayer";
        private const string BridgeClass = "gg.ezwall.unity.EzwallUnityBridge";
        private const string CallbackInterface = "gg.ezwall.unity.EzwallUnityCallback";

        private EzwallCallbackProxy _activeProxy;

        public void Configure(EzwallConfig config)
        {
            using (AndroidJavaClass bridge = new AndroidJavaClass(BridgeClass))
            {
                bridge.CallStatic("configure", config.BaseUrl, config.CollectGaid);
            }
        }

        public void ShowOfferwall(
            string placementId,
            string externalUserId,
            EzwallOptions options,
            Action onOpened,
            Action onClosed,
            Action<EzwallError> onError)
        {
            EzwallOptions effective = options ?? new EzwallOptions();
            string viewName = ViewToWireName(effective.View);
            EzwallCallbackProxy proxy = new EzwallCallbackProxy(onOpened, onClosed, onError);
            _activeProxy = proxy;

            using (AndroidJavaClass unityPlayer = new AndroidJavaClass(UnityPlayerClass))
            using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaClass bridge = new AndroidJavaClass(BridgeClass))
            {
                bridge.CallStatic(
                    "showOfferwall",
                    activity,
                    placementId ?? string.Empty,
                    externalUserId ?? string.Empty,
                    viewName,
                    effective.SubId1 ?? string.Empty,
                    effective.SubId2 ?? string.Empty,
                    effective.SubId3 ?? string.Empty,
                    proxy);
            }
        }

        public void ShowOfferwallWithSessionUrl(
            string sessionUrl,
            Action onOpened,
            Action onClosed,
            Action<EzwallError> onError)
        {
            EzwallCallbackProxy proxy = new EzwallCallbackProxy(onOpened, onClosed, onError);
            _activeProxy = proxy;

            using (AndroidJavaClass unityPlayer = new AndroidJavaClass(UnityPlayerClass))
            using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaClass bridge = new AndroidJavaClass(BridgeClass))
            {
                bridge.CallStatic(
                    "showOfferwallWithSessionUrl",
                    activity,
                    sessionUrl ?? string.Empty,
                    proxy);
            }
        }

        private static string ViewToWireName(EzwallView view)
        {
            switch (view)
            {
                case EzwallView.Offers:
                    return "OFFERS";
                case EzwallView.Surveys:
                    return "SURVEYS";
                default:
                    return "ALL";
            }
        }

        private sealed class EzwallCallbackProxy : AndroidJavaProxy
        {
            private readonly Action _onOpened;
            private readonly Action _onClosed;
            private readonly Action<EzwallError> _onError;

            public EzwallCallbackProxy(
                Action onOpened,
                Action onClosed,
                Action<EzwallError> onError)
                : base(CallbackInterface)
            {
                _onOpened = onOpened;
                _onClosed = onClosed;
                _onError = onError;
            }

            // Invoked from Android UI thread by gg.ezwall.unity.EzwallUnityBridge.
            public void onOpened()
            {
                if (_onOpened != null)
                {
                    _onOpened();
                }
            }

            public void onClosed()
            {
                if (_onClosed != null)
                {
                    _onClosed();
                }
            }

            public void onError(string code, string message)
            {
                if (_onError != null)
                {
                    _onError(new EzwallError(EzwallError.ParseNativeCode(code), message));
                }
            }
        }
#else
        public void Configure(EzwallConfig config)
        {
            Debug.Log("[Ezwall] Configure called on non-Android platform (" + config.BaseUrl + "). Offerwall launch runs on Android devices only.");
        }

        public void ShowOfferwall(
            string placementId,
            string externalUserId,
            EzwallOptions options,
            Action onOpened,
            Action onClosed,
            Action<EzwallError> onError)
        {
            if (onError != null)
            {
                onError(new EzwallError(
                    EzwallErrorCode.UnsupportedPlatform,
                    "Ezwall Android SDK is supported only on Android builds."));
            }
        }

        public void ShowOfferwallWithSessionUrl(
            string sessionUrl,
            Action onOpened,
            Action onClosed,
            Action<EzwallError> onError)
        {
            if (onError != null)
            {
                onError(new EzwallError(
                    EzwallErrorCode.UnsupportedPlatform,
                    "Ezwall Android SDK is supported only on Android builds."));
            }
        }
#endif
    }
}
