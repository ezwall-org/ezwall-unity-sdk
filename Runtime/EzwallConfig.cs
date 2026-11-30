using System;

namespace EzwallSdk
{
    /// <summary>
    /// Global configuration for the Ezwall Android Offerwall SDK.
    /// </summary>
    public sealed class EzwallConfig
    {
        public const string DefaultBaseUrl = "https://ezwall.org";

        public string BaseUrl { get; private set; }
        public bool CollectGaid { get; private set; }

        public EzwallConfig(string baseUrl = DefaultBaseUrl, bool collectGaid = true)
        {
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                BaseUrl = DefaultBaseUrl;
            }
            else
            {
                BaseUrl = baseUrl.Trim();
            }
            CollectGaid = collectGaid;
        }
    }
}
