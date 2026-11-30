using System;
using EzwallSdk.Internal;

namespace EzwallSdk
{
    /// <summary>
    /// Public entry point for the Ezwall Unity Android Offerwall SDK.
    /// Wraps gg.ezwall.sdk.Ezwall and delivers all callbacks on the Unity main thread.
    /// </summary>
    public static class Ezwall
    {
        public static event Action OnOpened;
        public static event Action OnClosed;
        public static event Action<EzwallError> OnError;

        private static EzwallConfig _config = new EzwallConfig();
        private static IEzwallNativeBridge _bridge = new UnityAndroidEzwallBridge();
        private static Action<Action> _dispatch = DispatchToUnityMainThread;

        /// <summary>
        /// Configure the Ezwall host origin and optional GAID collection.
        /// Must be called from the Unity main thread before launching the offerwall.
        /// </summary>
        public static void Configure(EzwallConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException("config");
            }
            string normalized = NormalizeBaseUrl(config.BaseUrl);
            if (normalized == null)
            {
                throw new ArgumentException("Ezwall baseUrl must be a valid HTTPS origin without path or query.", "config");
            }

            EzwallMainThreadDispatcher.EnsureInitialized();
            EzwallConfig effective = new EzwallConfig(normalized, config.CollectGaid);
            _config = effective;
            _bridge.Configure(effective);
        }

        public static EzwallConfig GetConfig()
        {
            return _config;
        }

        /// <summary>
        /// Quick launch: opens the hosted Ezwall offerwall without a server session request.
        /// Never embed a placement API key in your Unity build.
        /// </summary>
        public static void ShowOfferwall(
            string placementId,
            string externalUserId,
            EzwallOptions options = null,
            IEzwallListener listener = null)
        {
            EzwallMainThreadDispatcher.EnsureInitialized();

            if (string.IsNullOrWhiteSpace(placementId) || string.IsNullOrWhiteSpace(externalUserId))
            {
                DispatchError(
                    listener,
                    new EzwallError(
                        EzwallErrorCode.InvalidParameters,
                        "placementId and externalUserId must not be empty."));
                return;
            }

            _bridge.ShowOfferwall(
                placementId,
                externalUserId,
                options ?? new EzwallOptions(),
                delegate { DispatchOpened(listener); },
                delegate { DispatchClosed(listener); },
                delegate(EzwallError err) { DispatchError(listener, err); });
        }

        /// <summary>
        /// Secure server session launch: opens a single-use URL returned by your game server
        /// from POST /api/v1/partner/sessions (omitting embed_origin for Android App placements).
        /// </summary>
        public static void ShowOfferwallWithSessionUrl(
            string sessionUrl,
            IEzwallListener listener = null)
        {
            EzwallMainThreadDispatcher.EnsureInitialized();

            if (string.IsNullOrWhiteSpace(sessionUrl))
            {
                DispatchError(
                    listener,
                    new EzwallError(
                        EzwallErrorCode.InvalidSessionUrl,
                        "sessionUrl must not be empty."));
                return;
            }

            _bridge.ShowOfferwallWithSessionUrl(
                sessionUrl,
                delegate { DispatchOpened(listener); },
                delegate { DispatchClosed(listener); },
                delegate(EzwallError err) { DispatchError(listener, err); });
        }

        internal static string NormalizeBaseUrl(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }
            string trimmed = raw.Trim().TrimEnd('/');
            Uri uri;
            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out uri))
            {
                return null;
            }
            if (!string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            if (string.IsNullOrEmpty(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo))
            {
                return null;
            }
            if (!string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            {
                return null;
            }
            if (uri.AbsolutePath != "/" && !string.IsNullOrEmpty(uri.AbsolutePath))
            {
                return null;
            }
            string host = uri.Host.ToLowerInvariant();
            if (uri.IsDefaultPort || uri.Port == 443)
            {
                return "https://" + host;
            }
            return "https://" + host + ":" + uri.Port;
        }

        internal static void SetDependenciesForTests(IEzwallNativeBridge bridge, Action<Action> dispatcher)
        {
            _bridge = bridge ?? new UnityAndroidEzwallBridge();
            _dispatch = dispatcher ?? DispatchToUnityMainThread;
            _config = new EzwallConfig();
            OnOpened = null;
            OnClosed = null;
            OnError = null;
        }

        private static void DispatchToUnityMainThread(Action action)
        {
            EzwallMainThreadDispatcher.Enqueue(action);
        }

        private static void DispatchOpened(IEzwallListener listener)
        {
            _dispatch(delegate
            {
                if (listener != null)
                {
                    listener.OnOpened();
                }
                Action handler = OnOpened;
                if (handler != null)
                {
                    handler();
                }
            });
        }

        private static void DispatchClosed(IEzwallListener listener)
        {
            _dispatch(delegate
            {
                if (listener != null)
                {
                    listener.OnClosed();
                }
                Action handler = OnClosed;
                if (handler != null)
                {
                    handler();
                }
            });
        }

        private static void DispatchError(IEzwallListener listener, EzwallError error)
        {
            EzwallError safeError = error ?? new EzwallError(EzwallErrorCode.Unknown, "Unknown Ezwall SDK error.");
            _dispatch(delegate
            {
                if (listener != null)
                {
                    listener.OnError(safeError);
                }
                Action<EzwallError> handler = OnError;
                if (handler != null)
                {
                    handler(safeError);
                }
            });
        }
    }
}
