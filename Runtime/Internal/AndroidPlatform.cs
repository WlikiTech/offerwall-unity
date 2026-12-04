#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace RewardrailOfferwall.Internal
{
    /// <summary>Calls the Kotlin SDK (com.rewardrail:offerwall) through JNI. No Java bridge is needed.</summary>
    internal sealed class AndroidPlatform : IRewardrailPlatform
    {
        private const string Package = "com.rewardrail.offerwall.";

        private AndroidJavaClass sdk;
        private Listener listener;   // the SDK holds it too; kept here so it lives as long as the plugin

        private AndroidJavaClass Sdk
        {
            get { return sdk ?? (sdk = new AndroidJavaClass(Package + "Rewardrail")); }
        }

        public bool Init(string placementKey, RewardrailOptions options, bool advertisingIdConsent)
        {
            try
            {
                using (AndroidJavaObject activity = CurrentActivity())
                using (AndroidJavaObject builder = new AndroidJavaObject(Package + "OfferwallConfig$Builder", activity, placementKey))
                {
                    if (!string.IsNullOrEmpty(options.Endpoint))
                    {
                        builder.Call<AndroidJavaObject>("endpoint", options.Endpoint).Dispose();
                    }
                    builder.Call<AndroidJavaObject>("fullscreen", options.Fullscreen).Dispose();
                    if (options.LoaderBackgroundColor.HasValue)
                    {
                        builder.Call<AndroidJavaObject>("loaderBackgroundColor", ToArgb(options.LoaderBackgroundColor.Value)).Dispose();
                    }
                    builder.Call<AndroidJavaObject>("advertisingIdConsent", advertisingIdConsent).Dispose();

                    using (AndroidJavaObject config = builder.Call<AndroidJavaObject>("build"))
                    {
                        Sdk.CallStatic("init", config);
                    }
                }
                return true;
            }
            catch (Exception e)
            {
                Rewardrail.Fail(RewardrailErrorCode.InvalidConfig, JavaMessage(e));
                return false;
            }
        }

        public bool SetUser(string userId, long timestamp, string signature)
        {
            try
            {
                using (AndroidJavaObject link = new AndroidJavaObject(Package + "UserLink", userId, timestamp, signature))
                {
                    Sdk.CallStatic("setUser", link);
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Rewardrail] SetUser: " + JavaMessage(e));
                return false;
            }
        }

        public void ShowOfferwall()
        {
            try
            {
                if (listener == null) listener = new Listener();
                using (AndroidJavaObject activity = CurrentActivity())
                {
                    Sdk.CallStatic("showOfferwall", activity, listener);
                }
            }
            catch (Exception e)
            {
                Rewardrail.Fail(RewardrailErrorCode.Unknown, "The offerwall could not open: " + JavaMessage(e));
            }
        }

        public void SetAdvertisingIdConsent(bool granted)
        {
            try
            {
                Sdk.CallStatic("setAdvertisingIdConsent", granted);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Rewardrail] SetAdvertisingIdConsent: " + JavaMessage(e));
            }
        }

        public void SetAdvertisingId(string idfa)
        {
            // iOS only. On Android the SDK reads the Advertising ID itself, after SetAdvertisingIdConsent(true).
        }

        private static AndroidJavaObject CurrentActivity()
        {
            using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                return player.GetStatic<AndroidJavaObject>("currentActivity");
            }
        }

        private static int ToArgb(Color32 c)
        {
            return unchecked((int)(((uint)c.a << 24) | ((uint)c.r << 16) | ((uint)c.g << 8) | c.b));
        }

        /// <summary>"java.lang.IllegalArgumentException: Rewardrail: …" → "Rewardrail: …" (first line only).</summary>
        private static string JavaMessage(Exception e)
        {
            string message = e.Message ?? e.GetType().Name;
            int newline = message.IndexOf('\n');
            if (newline >= 0) message = message.Substring(0, newline);
            if (message.StartsWith("java.", StringComparison.Ordinal) || message.StartsWith("kotlin.", StringComparison.Ordinal))
            {
                int colon = message.IndexOf(": ", StringComparison.Ordinal);
                if (colon >= 0) message = message.Substring(colon + 2);
            }
            return message.Trim();
        }

        /// <summary>
        /// com.rewardrail.offerwall.OfferwallListener. The SDK calls it on the Java UI thread; each event is queued for
        /// Unity's main thread. While the offerwall covers the game Unity is paused, so queued events run when the game
        /// resumes. All four methods are implemented: the interface's default methods are not called through a proxy.
        /// </summary>
        [Preserve]
        private sealed class Listener : AndroidJavaProxy
        {
            [Preserve]
            public Listener() : base(Package + "OfferwallListener")
            {
            }

            [Preserve]
            public void onOfferwallShowed()
            {
                RewardrailDispatcher.Post(Rewardrail.RaiseShowed);
            }

            [Preserve]
            public void onOfferwallClosed()
            {
                RewardrailDispatcher.Post(Rewardrail.RaiseClosed);
            }

            [Preserve]
            public void onOfferStarted(string offerId)
            {
                RewardrailDispatcher.Post(() => Rewardrail.RaiseOfferStarted(offerId));
            }

            [Preserve]
            public void onFailed(AndroidJavaObject error)
            {
                string nativeCode = null;
                string message = null;
                try
                {
                    using (AndroidJavaObject code = error.Call<AndroidJavaObject>("getCode"))
                    {
                        nativeCode = code.Call<string>("name");
                    }
                    message = error.Call<string>("getMessage");
                }
                catch (Exception e)
                {
                    message = "The offerwall failed (" + e.GetType().Name + ").";
                }

                RewardrailError result = new RewardrailError(RewardrailError.ParseNativeCode(nativeCode), message, nativeCode);
                RewardrailDispatcher.Post(() => Rewardrail.RaiseFailed(result));
            }
        }
    }
}
#endif
