using System;

namespace EzwallSdk.Internal
{
    public interface IEzwallNativeBridge
    {
        void Configure(EzwallConfig config);
        void ShowOfferwall(
            string placementId,
            string externalUserId,
            EzwallOptions options,
            Action onOpened,
            Action onClosed,
            Action<EzwallError> onError);
        void ShowOfferwallWithSessionUrl(
            string sessionUrl,
            Action onOpened,
            Action onClosed,
            Action<EzwallError> onError);
    }
}
