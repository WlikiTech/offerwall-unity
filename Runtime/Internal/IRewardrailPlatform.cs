namespace RewardrailOfferwall.Internal
{
    /// <summary>One native SDK (Android, iOS) or the stub for every other platform.</summary>
    internal interface IRewardrailPlatform
    {
        /// <returns>True when the native SDK accepted the config.</returns>
        bool Init(string placementKey, RewardrailOptions options, bool advertisingIdConsent);

        /// <returns>True when the native SDK accepted the user link.</returns>
        bool SetUser(string userId, long timestamp, string signature);

        void ShowOfferwall();

        void SetAdvertisingIdConsent(bool granted);

        void SetAdvertisingId(string idfa);
    }
}
