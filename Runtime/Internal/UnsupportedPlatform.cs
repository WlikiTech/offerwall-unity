using UnityEngine;

namespace RewardrailOfferwall.Internal
{
    /// <summary>
    /// The Unity Editor and every platform other than Android and iOS: nothing opens, the game keeps running, and
    /// <see cref="Rewardrail.ShowOfferwall"/> reports <see cref="RewardrailErrorCode.UnsupportedPlatform"/>.
    /// </summary>
    internal sealed class UnsupportedPlatform : IRewardrailPlatform
    {
        private const string Why = "The Rewardrail offerwall runs only in Android and iOS builds. In the Unity Editor and on other platforms the plugin is a stub: build to a device to test it.";

        public bool Init(string placementKey, RewardrailOptions options, bool advertisingIdConsent)
        {
            Debug.LogWarning("[Rewardrail] Init: " + Why + " (platform: " + Application.platform + ")");
            return true;
        }

        public bool SetUser(string userId, long timestamp, string signature)
        {
            return true;   // already checked by UserLinkCheck, as the native SDKs would
        }

        public void ShowOfferwall()
        {
            Debug.LogWarning("[Rewardrail] ShowOfferwall: " + Why);
            Rewardrail.Fail(RewardrailErrorCode.UnsupportedPlatform, Why);
        }

        public void SetAdvertisingIdConsent(bool granted)
        {
        }

        public void SetAdvertisingId(string idfa)
        {
        }
    }
}
