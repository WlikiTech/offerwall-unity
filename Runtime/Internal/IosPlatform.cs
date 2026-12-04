#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine;

namespace RewardrailOfferwall.Internal
{
    /// <summary>
    /// Calls the Swift SDK (RewardrailOfferwall pod) through Plugins/iOS/RewardrailUnityBridge.mm. Events come back
    /// through UnitySendMessage on the RewardrailCallbacks GameObject (see <see cref="RewardrailDispatcher"/>).
    /// </summary>
    internal sealed class IosPlatform : IRewardrailPlatform
    {
        [DllImport("__Internal")]
        private static extern int RewardrailUnity_Init(string placementKey, string endpoint, int fullscreen, int hasLoaderColor, float red, float green, float blue, float alpha);

        [DllImport("__Internal")]
        private static extern int RewardrailUnity_SetUser(string userId, long timestamp, string signature);

        [DllImport("__Internal")]
        private static extern void RewardrailUnity_SetAdvertisingId(string idfa);

        [DllImport("__Internal")]
        private static extern void RewardrailUnity_ShowOfferwall();

        public bool Init(string placementKey, RewardrailOptions options, bool advertisingIdConsent)
        {
            Color32 c = options.LoaderBackgroundColor.HasValue ? options.LoaderBackgroundColor.Value : new Color32(0, 0, 0, 0);
            return RewardrailUnity_Init(
                placementKey,
                string.IsNullOrEmpty(options.Endpoint) ? null : options.Endpoint,
                options.Fullscreen ? 1 : 0,
                options.LoaderBackgroundColor.HasValue ? 1 : 0,
                c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f) != 0;
        }

        public bool SetUser(string userId, long timestamp, string signature)
        {
            return RewardrailUnity_SetUser(userId, timestamp, signature) != 0;
        }

        public void ShowOfferwall()
        {
            RewardrailUnity_ShowOfferwall();
        }

        public void SetAdvertisingIdConsent(bool granted)
        {
            // Android only. On iOS pass the IDFA with SetAdvertisingId after App Tracking Transparency allows it.
        }

        public void SetAdvertisingId(string idfa)
        {
            RewardrailUnity_SetAdvertisingId(string.IsNullOrEmpty(idfa) ? null : idfa);
        }
    }
}
#endif
