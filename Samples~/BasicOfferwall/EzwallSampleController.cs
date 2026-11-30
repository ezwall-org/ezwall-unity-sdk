using UnityEngine;
using EzwallSdk;

namespace EzwallSdk.Samples
{
    /// <summary>
    /// Minimal MonoBehaviour demonstrating Ezwall configuration, Quick launch,
    /// Secure session launch, and refreshing player currency on wall close.
    /// </summary>
    public class EzwallSampleController : MonoBehaviour, IEzwallListener
    {
        [Header("Ezwall Configuration")]
        [SerializeField] private string baseUrl = EzwallConfig.DefaultBaseUrl;
        [SerializeField] private bool collectGaid = true;
        [SerializeField] private string placementId = "11111111-1111-4111-8111-111111111111";

        private void Awake()
        {
            Ezwall.Configure(new EzwallConfig(baseUrl, collectGaid));
        }

        /// <summary>
        /// Wire this to an "Earn Free Gems" UI button for Quick launch.
        /// Replace "player-123" with your authenticated player ID (Firebase UID, PlayFab ID, etc.).
        /// </summary>
        public void OpenOfferwallQuickLaunch(string authenticatedPlayerId)
        {
            EzwallOptions options = new EzwallOptions(
                view: EzwallView.All,
                subId1: "store_screen");

            Ezwall.ShowOfferwall(placementId, authenticatedPlayerId, options, this);
        }

        /// <summary>
        /// Wire this after your game server calls POST /api/v1/partner/sessions
        /// and returns the single-use iframe_url.
        /// </summary>
        public void OpenOfferwallWithSessionUrl(string oneTimeSessionUrlFromServer)
        {
            Ezwall.ShowOfferwallWithSessionUrl(oneTimeSessionUrlFromServer, this);
        }

        public void OnOpened()
        {
            Debug.Log("[EzwallSample] Offerwall opened.");
            // Optional: pause background music or gameplay timers here.
        }

        public void OnClosed()
        {
            Debug.Log("[EzwallSample] Offerwall closed. Refreshing player balance from server...");
            // Fetch updated player currency from your backend / Firebase / PlayFab here.
        }

        public void OnError(EzwallError error)
        {
            Debug.LogWarning("[EzwallSample] Offerwall error: " + error);
        }
    }
}
