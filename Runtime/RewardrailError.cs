using System;

namespace RewardrailOfferwall
{
    /// <summary>Why the offerwall did not open, or why a setting was refused.</summary>
    public enum RewardrailErrorCode
    {
        /// <summary>A code this plugin version does not know (see <see cref="RewardrailError.NativeCode"/>).</summary>
        Unknown = 0,

        /// <summary><see cref="Rewardrail.Init"/> was not called.</summary>
        NotInitialized,

        /// <summary>The placement key is empty or the endpoint is not https.</summary>
        InvalidConfig,

        /// <summary><see cref="Rewardrail.SetUser"/> was not called.</summary>
        NoUser,

        /// <summary>The user link is malformed (empty or too long user id, signature not 64 hex characters).</summary>
        InvalidUserLink,

        /// <summary>The user link is not signed with this app's secret, or it is older than 15 minutes.</summary>
        BadSignature,

        /// <summary>The app is not live on Rewardrail yet (or was paused).</summary>
        NotLive,

        /// <summary>No internet, or Rewardrail could not be reached.</summary>
        Network,

        /// <summary>Too many opens in a short time.</summary>
        RateLimited,

        /// <summary>Rewardrail answered with an error.</summary>
        Server,

        /// <summary>Android: the device has no working WebView.</summary>
        WebViewUnavailable,

        /// <summary>The Unity Editor or a platform other than Android and iOS: the offerwall does not exist there.</summary>
        UnsupportedPlatform,
    }

    /// <summary>Why the offerwall did not open, in words you can log.</summary>
    public sealed class RewardrailError
    {
        /// <summary>What went wrong.</summary>
        public RewardrailErrorCode Code { get; private set; }

        /// <summary>Why, in words you can log.</summary>
        public string Message { get; private set; }

        /// <summary>The code exactly as the native SDK named it (for example NOT_LIVE or notLive), or null.</summary>
        public string NativeCode { get; private set; }

        internal RewardrailError(RewardrailErrorCode code, string message, string nativeCode)
        {
            Code = code;
            Message = message ?? string.Empty;
            NativeCode = nativeCode;
        }

        /// <summary>"RewardrailError(Code: Message)".</summary>
        public override string ToString()
        {
            return "RewardrailError(" + Code + ": " + Message + ")";
        }

        /// <summary>Android names (NOT_LIVE) and iOS names (notLive) map to the same code.</summary>
        internal static RewardrailErrorCode ParseNativeCode(string nativeCode)
        {
            if (string.IsNullOrEmpty(nativeCode)) return RewardrailErrorCode.Unknown;
            string compact = nativeCode.Replace("_", string.Empty).Trim();
            foreach (RewardrailErrorCode code in Enum.GetValues(typeof(RewardrailErrorCode)))
            {
                if (string.Equals(code.ToString(), compact, StringComparison.OrdinalIgnoreCase)) return code;
            }
            return RewardrailErrorCode.Unknown;
        }

        /// <summary>"code|message" as sent by the iOS bridge.</summary>
        internal static RewardrailError FromPayload(string payload)
        {
            payload = payload ?? string.Empty;
            int bar = payload.IndexOf('|');
            string nativeCode = bar < 0 ? payload : payload.Substring(0, bar);
            string message = bar < 0 ? string.Empty : payload.Substring(bar + 1);
            return new RewardrailError(ParseNativeCode(nativeCode), message, nativeCode);
        }
    }
}
