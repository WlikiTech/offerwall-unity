using UnityEngine;

namespace RewardrailOfferwall
{
    /// <summary>How the offerwall opens in this game. Every setting is optional.</summary>
    /// <example>
    /// <code>
    /// Rewardrail.Init("pk_…", new RewardrailOptions
    /// {
    ///     Fullscreen = true,
    ///     LoaderBackgroundColor = new Color32(0x10, 0x18, 0x28, 0xFF),
    /// });
    /// </code>
    /// </example>
    public sealed class RewardrailOptions
    {
        /// <summary>
        /// Rewardrail's server. Leave it null (production, https://offer.trackopia.in). Set it only for a test server;
        /// it must use https, except for a local address (for example http://10.0.2.2:8200 from the Android emulator,
        /// http://127.0.0.1:8200 from the iOS simulator).
        /// </summary>
        public string Endpoint { get; set; }

        /// <summary>Hide the status bar (and on Android the navigation bar) while the offerwall is open.</summary>
        public bool Fullscreen { get; set; }

        /// <summary>The colour behind the loading spinner (your brand colour). Null: the native default.</summary>
        public Color32? LoaderBackgroundColor { get; set; }

        /// <summary>
        /// Android only. True only after the user agreed to personalised ads on your consent screen. Null keeps the
        /// last value given to <see cref="Rewardrail.SetAdvertisingIdConsent"/> (false by default).
        /// </summary>
        public bool? AdvertisingIdConsent { get; set; }
    }
}
