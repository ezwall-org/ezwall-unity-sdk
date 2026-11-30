using System;

namespace EzwallSdk
{
    /// <summary>
    /// Error codes returned by the Ezwall Android SDK or Unity wrapper.
    /// </summary>
    public enum EzwallErrorCode
    {
        InvalidConfig = 0,
        InvalidParameters = 1,
        InvalidSessionUrl = 2,
        NetworkError = 3,
        ExternalBrowserUnavailable = 4,
        UnsupportedPlatform = 5,
        Unknown = 6
    }

    /// <summary>
    /// Error payload delivered to listeners and Ezwall.OnError.
    /// </summary>
    public sealed class EzwallError
    {
        public EzwallErrorCode Code { get; private set; }
        public string Message { get; private set; }

        public EzwallError(EzwallErrorCode code, string message)
        {
            Code = code;
            Message = message ?? string.Empty;
        }

        public static EzwallErrorCode ParseNativeCode(string rawCode)
        {
            if (string.IsNullOrWhiteSpace(rawCode))
            {
                return EzwallErrorCode.Unknown;
            }

            switch (rawCode.Trim().ToUpperInvariant())
            {
                case "INVALID_CONFIG":
                    return EzwallErrorCode.InvalidConfig;
                case "INVALID_PARAMETERS":
                    return EzwallErrorCode.InvalidParameters;
                case "INVALID_SESSION_URL":
                    return EzwallErrorCode.InvalidSessionUrl;
                case "NETWORK_ERROR":
                    return EzwallErrorCode.NetworkError;
                case "EXTERNAL_BROWSER_UNAVAILABLE":
                    return EzwallErrorCode.ExternalBrowserUnavailable;
                case "UNSUPPORTED_PLATFORM":
                    return EzwallErrorCode.UnsupportedPlatform;
                default:
                    return EzwallErrorCode.Unknown;
            }
        }

        public override string ToString()
        {
            return "EzwallError(" + Code + "): " + Message;
        }
    }
}
