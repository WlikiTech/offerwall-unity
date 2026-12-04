using System;
using RewardrailOfferwall.Internal;
using UnityEngine;

namespace RewardrailOfferwall
{
    /// <summary>
    /// Rewardrail Offerwall for Unity: a thin wrapper over the native Android and iOS SDKs.
    /// </summary>
    /// <example>
    /// <code>
    /// // once, at startup
    /// Rewardrail.Init("pk_…");
    ///
    /// // when the user taps "Earn coins": a user link signed by YOUR server, then open
    /// Rewardrail.SetUser(link.userId, link.timestamp, link.signature);
    /// Rewardrail.ShowOfferwall();
    /// </code>
    /// </example>
    /// <remarks>
    /// Call everything from Unity's main thread. Every event is raised on Unity's main thread. Problems are reported
    /// through <see cref="OnFailed"/>, never as exceptions. Rewards reach your server through the app's reward
    /// callback (set in the Rewardrail panel), never through the game.
    /// </remarks>
    public static class Rewardrail
    {
        /// <summary>The version of this Unity plugin.</summary>
        public const string Version = "0.1.0";

        /// <summary>The offers are on screen.</summary>
        public static event Action OnOfferwallShowed;

        /// <summary>The user started an offer (its id); the store or the advertiser's page opens next.</summary>
        public static event Action<string> OnOfferStarted;

        /// <summary>The user closed the offerwall. Refresh the user's balance from your server here.</summary>
        public static event Action OnOfferwallClosed;

        /// <summary>The offerwall could not open, or a setting was refused. <see cref="RewardrailError.Message"/> says why.</summary>
        public static event Action<RewardrailError> OnFailed;

        /// <summary>True after <see cref="Init"/> was accepted by the native SDK.</summary>
        public static bool IsInitialized { get; private set; }

        private static IRewardrailPlatform platform;
        private static RewardrailError userError;
        private static bool advertisingIdConsent;

        private static IRewardrailPlatform Platform
        {
            get { return platform ?? (platform = CreatePlatform()); }
        }

        /// <summary>
        /// Starts the SDK. Call once, at startup (for example in the Awake of your first scene). Safe to call again
        /// with new options.
        /// </summary>
        /// <param name="placementKey">The app's placement key from the Rewardrail panel (Apps &amp; pages › your app › Keys).</param>
        /// <param name="options">How the offerwall opens; null for the defaults.</param>
        public static void Init(string placementKey, RewardrailOptions options = null)
        {
            RewardrailDispatcher.Ensure();
            options = options ?? new RewardrailOptions();
            if (options.AdvertisingIdConsent.HasValue)
            {
                advertisingIdConsent = options.AdvertisingIdConsent.Value;
            }

            if (string.IsNullOrEmpty(placementKey) || placementKey.Trim().Length == 0)
            {
                IsInitialized = false;
                Fail(RewardrailErrorCode.InvalidConfig, "The placement key is empty. Copy it from the Rewardrail panel (Apps & pages › your app › Keys).");
                return;
            }

            IsInitialized = Platform.Init(placementKey.Trim(), options, advertisingIdConsent);
        }

        /// <summary>
        /// The user, signed by your server. Set it again, with a fresh signature, before each <see cref="ShowOfferwall"/>:
        /// a signature is good for 15 minutes.
        /// <code>signature = HMAC-SHA256( placementKey + "|" + userId + "|" + timestamp , appSecret )   // lowercase hex</code>
        /// </summary>
        /// <param name="userId">Your id for the user, 1–120 characters (it comes back in the reward callback as {user_id}).</param>
        /// <param name="timestamp">Unix time in seconds when your server signed it.</param>
        /// <param name="signature">64 hex characters (HMAC-SHA256).</param>
        /// <returns>False when the link is malformed; the next <see cref="ShowOfferwall"/> then fails with <see cref="RewardrailErrorCode.InvalidUserLink"/>.</returns>
        public static bool SetUser(string userId, long timestamp, string signature)
        {
            RewardrailDispatcher.Ensure();
            string problem = UserLinkCheck.Problem(userId, timestamp, signature);
            if (problem == null && !Platform.SetUser(userId, timestamp, signature))
            {
                problem = "The native SDK refused the user link: userId must be 1–120 characters and signature 64 hex characters.";
            }

            if (problem != null)
            {
                userError = new RewardrailError(RewardrailErrorCode.InvalidUserLink, problem, null);
                Debug.LogWarning("[Rewardrail] SetUser: " + problem);
                return false;
            }

            userError = null;
            return true;
        }

        /// <summary>
        /// Opens the offerwall over the game. Problems come back in <see cref="OnFailed"/>.
        /// </summary>
        public static void ShowOfferwall()
        {
            RewardrailDispatcher.Ensure();
            if (userError != null)
            {
                RewardrailError error = userError;
                RewardrailDispatcher.Post(() => RaiseFailed(error));
                return;
            }

            Platform.ShowOfferwall();
        }

        /// <summary>
        /// Android only. The user changed their ads choice on your consent screen. With true, the Advertising ID is
        /// sent (only if the game includes com.google.android.gms:play-services-ads-identifier). No effect on iOS:
        /// use <see cref="SetAdvertisingId"/> there.
        /// </summary>
        public static void SetAdvertisingIdConsent(bool granted)
        {
            advertisingIdConsent = granted;
            Platform.SetAdvertisingIdConsent(granted);
        }

        /// <summary>
        /// iOS only. The IDFA, only after the user tapped "Allow" on your App Tracking Transparency prompt. Pass null
        /// when they take it back. The SDK never reads the IDFA itself. No effect on Android: use
        /// <see cref="SetAdvertisingIdConsent"/> there.
        /// </summary>
        public static void SetAdvertisingId(string idfa)
        {
            Platform.SetAdvertisingId(idfa);
        }

        // ── internal ────────────────────────────────────────────────────────────────────────────────────────────

        internal static void Fail(RewardrailErrorCode code, string message)
        {
            RewardrailError error = new RewardrailError(code, message, null);
            RewardrailDispatcher.Post(() => RaiseFailed(error));
        }

        internal static void RaiseShowed()
        {
            Action handler = OnOfferwallShowed;
            if (handler != null) handler();
        }

        internal static void RaiseOfferStarted(string offerId)
        {
            Action<string> handler = OnOfferStarted;
            if (handler != null) handler(offerId ?? string.Empty);
        }

        internal static void RaiseClosed()
        {
            Action handler = OnOfferwallClosed;
            if (handler != null) handler();
        }

        internal static void RaiseFailed(RewardrailError error)
        {
            Action<RewardrailError> handler = OnFailed;
            if (handler != null)
            {
                handler(error);
            }
            else
            {
                Debug.LogWarning("[Rewardrail] " + error + " (subscribe to Rewardrail.OnFailed to handle it)");
            }
        }

        private static IRewardrailPlatform CreatePlatform()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidPlatform();
#elif UNITY_IOS && !UNITY_EDITOR
            return new IosPlatform();
#else
            return new UnsupportedPlatform();
#endif
        }

        // Enter Play Mode without a domain reload keeps statics: start clean each time.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnOfferwallShowed = null;
            OnOfferStarted = null;
            OnOfferwallClosed = null;
            OnFailed = null;
            IsInitialized = false;
            platform = null;
            userError = null;
            advertisingIdConsent = false;
        }
    }
}
