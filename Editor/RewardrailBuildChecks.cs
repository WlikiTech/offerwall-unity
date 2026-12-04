using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RewardrailOfferwall.Editor
{
    /// <summary>Stops a build early, with a clear message, when the player settings cannot run the native SDKs.</summary>
    public sealed class RewardrailBuildChecks : IPreprocessBuildWithReport
    {
        private const int MinimumAndroidApi = 23;

        public int callbackOrder
        {
            get { return 0; }
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            BuildTarget target = report.summary.platform;
            if (target == BuildTarget.Android)
            {
                int api = (int)PlayerSettings.Android.minSdkVersion;
                if (api < MinimumAndroidApi)
                {
                    throw new BuildFailedException(
                        "Rewardrail Offerwall needs Android 6.0 (API " + MinimumAndroidApi + ") or later. Set Project Settings › Player › Android › " +
                        "Other Settings › Minimum API Level to API level " + MinimumAndroidApi + " or higher (currently " +
                        (api == 0 ? "Automatic" : "API " + api) + ").");
                }
            }
            else if (target == BuildTarget.iOS)
            {
                string version = PlayerSettings.iOS.targetOSVersionString;
                System.Version parsed;
                if (!System.Version.TryParse(version, out parsed) || parsed.Major < 14)
                {
                    Debug.LogWarning("[Rewardrail] The iOS SDK needs iOS 14 or later; the Xcode project's deployment target is raised to 14.0 " +
                        "(Player › iOS › Target minimum iOS Version is " + version + "). Set it to 14.0 to silence this.");
                }
            }
        }
    }
}
