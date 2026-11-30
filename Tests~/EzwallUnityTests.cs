using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using EzwallSdk;
using EzwallSdk.Internal;
using UnityEngine;

namespace EzwallSdk.Tests
{
    internal sealed class RecordingBridge : IEzwallNativeBridge
    {
        public EzwallConfig LastConfig;
        public string LastPlacementId;
        public string LastExternalUserId;
        public EzwallOptions LastOptions;
        public string LastSessionUrl;
        public Action LastOnOpened;
        public Action LastOnClosed;
        public Action<EzwallError> LastOnError;

        public void Configure(EzwallConfig config)
        {
            LastConfig = config;
        }

        public void ShowOfferwall(
            string placementId,
            string externalUserId,
            EzwallOptions options,
            Action onOpened,
            Action onClosed,
            Action<EzwallError> onError)
        {
            LastPlacementId = placementId;
            LastExternalUserId = externalUserId;
            LastOptions = options;
            LastOnOpened = onOpened;
            LastOnClosed = onClosed;
            LastOnError = onError;
        }

        public void ShowOfferwallWithSessionUrl(
            string sessionUrl,
            Action onOpened,
            Action onClosed,
            Action<EzwallError> onError)
        {
            LastSessionUrl = sessionUrl;
            LastOnOpened = onOpened;
            LastOnClosed = onClosed;
            LastOnError = onError;
        }
    }

    internal sealed class RecordingListener : IEzwallListener
    {
        public int OpenedCount;
        public int ClosedCount;
        public readonly List<EzwallError> Errors = new List<EzwallError>();

        public void OnOpened() { OpenedCount++; }
        public void OnClosed() { ClosedCount++; }
        public void OnError(EzwallError error) { Errors.Add(error); }
    }

    public static class EzwallUnityTests
    {
        private static int _passed;

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception("ASSERTION FAILED: " + message);
            }
            _passed++;
        }

        private static void TestConfigureNormalizesAndValidatesOrigin()
        {
            RecordingBridge bridge = new RecordingBridge();
            Ezwall.SetDependenciesForTests(bridge, delegate(Action a) { a(); });

            Ezwall.Configure(new EzwallConfig("HTTPS://Dev.Ezwall.org/", false));
            Assert(Ezwall.GetConfig().BaseUrl == "https://dev.ezwall.org", "baseUrl lowercased and trimmed");
            Assert(Ezwall.GetConfig().CollectGaid == false, "collectGaid false preserved");
            Assert(bridge.LastConfig.BaseUrl == "https://dev.ezwall.org", "bridge received normalized config");

            bool threwHttp = false;
            try { Ezwall.Configure(new EzwallConfig("http://ezwall.org")); }
            catch (ArgumentException) { threwHttp = true; }
            Assert(threwHttp, "http scheme rejected");

            bool threwPath = false;
            try { Ezwall.Configure(new EzwallConfig("https://ezwall.org/wall")); }
            catch (ArgumentException) { threwPath = true; }
            Assert(threwPath, "baseUrl with path rejected");
        }

        private static void TestQuickLaunchAndMainThreadDispatch()
        {
            EzwallMainThreadDispatcher.ResetForTests();
            RecordingBridge bridge = new RecordingBridge();
            Ezwall.SetDependenciesForTests(bridge, null); // Uses real EzwallMainThreadDispatcher queue.

            RecordingListener listener = new RecordingListener();
            int staticOpened = 0;
            int staticClosed = 0;
            EzwallError staticError = null;
            Ezwall.OnOpened += delegate { staticOpened++; };
            Ezwall.OnClosed += delegate { staticClosed++; };
            Ezwall.OnError += delegate(EzwallError e) { staticError = e; };

            Ezwall.ShowOfferwall(
                "11111111-1111-4111-8111-111111111111",
                "player-42",
                new EzwallOptions(EzwallView.Offers, "shop", "v1", null),
                listener);

            Assert(bridge.LastPlacementId == "11111111-1111-4111-8111-111111111111", "placementId passed");
            Assert(bridge.LastExternalUserId == "player-42", "externalUserId passed");
            Assert(bridge.LastOptions.View == EzwallView.Offers, "view passed");
            Assert(bridge.LastOptions.SubId1 == "shop", "subId1 passed");

            // Simulate callbacks arriving from an Android background / UI thread.
            Thread worker = new Thread(delegate()
            {
                bridge.LastOnOpened();
                bridge.LastOnClosed();
                bridge.LastOnError(new EzwallError(EzwallErrorCode.NetworkError, "offline"));
            });
            worker.Start();
            worker.Join();

            // Must NOT have fired yet before Unity main thread FlushPending()!
            Assert(listener.OpenedCount == 0 && listener.ClosedCount == 0, "callbacks queued until main thread flush");

            int flushed = EzwallMainThreadDispatcher.FlushPending();
            Assert(flushed == 3, "flushed 3 queued callbacks");
            Assert(listener.OpenedCount == 1 && staticOpened == 1, "onOpened fired once on listener and static event");
            Assert(listener.ClosedCount == 1 && staticClosed == 1, "onClosed fired once on listener and static event");
            Assert(listener.Errors.Count == 1 && staticError != null && staticError.Code == EzwallErrorCode.NetworkError, "onError delivered");
        }

        private static void TestValidationErrorsWithoutNativeCall()
        {
            RecordingBridge bridge = new RecordingBridge();
            Ezwall.SetDependenciesForTests(bridge, delegate(Action a) { a(); });

            RecordingListener listener = new RecordingListener();
            Ezwall.ShowOfferwall("", "player-1", null, listener);
            Assert(bridge.LastPlacementId == null, "native bridge not called on blank placementId");
            Assert(listener.Errors.Count == 1 && listener.Errors[0].Code == EzwallErrorCode.InvalidParameters, "invalid parameters error reported");

            Ezwall.ShowOfferwallWithSessionUrl("   ", listener);
            Assert(bridge.LastSessionUrl == null, "native bridge not called on blank sessionUrl");
            Assert(listener.Errors.Count == 2 && listener.Errors[1].Code == EzwallErrorCode.InvalidSessionUrl, "invalid session url error reported");
        }

        private static void TestErrorCodeParsing()
        {
            Assert(EzwallError.ParseNativeCode("INVALID_CONFIG") == EzwallErrorCode.InvalidConfig, "INVALID_CONFIG");
            Assert(EzwallError.ParseNativeCode("INVALID_PARAMETERS") == EzwallErrorCode.InvalidParameters, "INVALID_PARAMETERS");
            Assert(EzwallError.ParseNativeCode("INVALID_SESSION_URL") == EzwallErrorCode.InvalidSessionUrl, "INVALID_SESSION_URL");
            Assert(EzwallError.ParseNativeCode("NETWORK_ERROR") == EzwallErrorCode.NetworkError, "NETWORK_ERROR");
            Assert(EzwallError.ParseNativeCode("EXTERNAL_BROWSER_UNAVAILABLE") == EzwallErrorCode.ExternalBrowserUnavailable, "EXTERNAL_BROWSER_UNAVAILABLE");
            Assert(EzwallError.ParseNativeCode("something_else") == EzwallErrorCode.Unknown, "unknown fallback");
        }

        private static void TestRealBridgePlatformBehavior()
        {
            AndroidJavaObject.RecordedStaticCalls.Clear();
            EzwallMainThreadDispatcher.ResetForTests();
            Ezwall.SetDependenciesForTests(new UnityAndroidEzwallBridge(), delegate(Action a) { a(); });

            Ezwall.Configure(new EzwallConfig("https://ezwall.org", false));
            RecordingListener listener = new RecordingListener();
            Ezwall.ShowOfferwall("11111111-1111-4111-8111-111111111111", "player-9", new EzwallOptions(EzwallView.Surveys, "s1", null, null), listener);

#if UNITY_ANDROID && !UNITY_EDITOR
            Assert(AndroidJavaObject.RecordedStaticCalls.Count == 2, "expected configure + showOfferwall JNI calls");
            Assert(AndroidJavaObject.RecordedStaticCalls[0].Key == "gg.ezwall.unity.EzwallUnityBridge.configure", "configure JNI method");
            Assert((string)AndroidJavaObject.RecordedStaticCalls[0].Value[0] == "https://ezwall.org", "configure baseUrl arg");
            Assert((bool)AndroidJavaObject.RecordedStaticCalls[0].Value[1] == false, "configure collectGaid arg");

            object[] showArgs = AndroidJavaObject.RecordedStaticCalls[1].Value;
            Assert(AndroidJavaObject.RecordedStaticCalls[1].Key == "gg.ezwall.unity.EzwallUnityBridge.showOfferwall", "showOfferwall JNI method");
            Assert(showArgs.Length == 8, "showOfferwall takes 8 arguments");
            for (int i = 0; i < showArgs.Length; i++)
            {
                Assert(showArgs[i] != null, "JNI argument " + i + " must never be null to avoid Unity signature mismatch");
            }
            Assert((string)showArgs[3] == "SURVEYS", "view wire name SURVEYS");
            Assert((string)showArgs[4] == "s1", "subId1 passed");
            Assert((string)showArgs[5] == "", "unset subId2 serialized as empty string for JNI safety");

            // Verify callback proxy method names match gg.ezwall.unity.EzwallUnityCallback exactly.
            object proxy = showArgs[7];
            MethodInfo mOpened = proxy.GetType().GetMethod("onOpened");
            MethodInfo mClosed = proxy.GetType().GetMethod("onClosed");
            MethodInfo mError = proxy.GetType().GetMethod("onError");
            Assert(mOpened != null && mClosed != null && mError != null, "callback proxy implements onOpened/onClosed/onError");
            mOpened.Invoke(proxy, null);
            mClosed.Invoke(proxy, null);
            mError.Invoke(proxy, new object[] { "NETWORK_ERROR", "no internet" });
            Assert(listener.OpenedCount == 1 && listener.ClosedCount == 1 && listener.Errors.Count == 1, "proxy forwarded all 3 events");
#else
            Assert(listener.Errors.Count == 1 && listener.Errors[0].Code == EzwallErrorCode.UnsupportedPlatform, "non-Android reports UnsupportedPlatform");
#endif
        }

        public static int Main()
        {
            TestConfigureNormalizesAndValidatesOrigin();
            TestQuickLaunchAndMainThreadDispatch();
            TestValidationErrorsWithoutNativeCall();
            TestErrorCodeParsing();
            TestRealBridgePlatformBehavior();
            Console.WriteLine("PASS: " + _passed + " assertions passed.");
            return 0;
        }
    }
}
