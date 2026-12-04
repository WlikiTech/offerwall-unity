namespace RewardrailOfferwall.Internal
{
    /// <summary>The same checks as the native UserLink, so a bad link is caught before it reaches either SDK.</summary>
    internal static class UserLinkCheck
    {
        // Unix seconds stay below this until the year 5138; milliseconds are far above it.
        private const long MaxUnixSeconds = 100000000000L;

        /// <returns>Why the link cannot be used, in words, or null.</returns>
        internal static string Problem(string userId, long timestamp, string signature)
        {
            if (userId == null || userId.Trim().Length == 0 || userId.Length > 120)
            {
                return "userId must be 1–120 characters.";
            }
            if (timestamp <= 0 || timestamp >= MaxUnixSeconds)
            {
                return "timestamp must be Unix time in seconds (not milliseconds), as signed by your server.";
            }
            if (signature == null || signature.Length != 64 || !IsHex(signature))
            {
                return "signature must be 64 hex characters (HMAC-SHA256).";
            }
            return null;
        }

        private static bool IsHex(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!hex) return false;
            }
            return true;
        }
    }
}
