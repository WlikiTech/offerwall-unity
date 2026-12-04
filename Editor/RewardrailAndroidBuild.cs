#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace RewardrailOfferwall.Editor
{
    /// <summary>
    /// The C# side calls the SDK's classes by name through JNI, so a minified (R8) build must keep them. Unity's
    /// unityLibrary module already lists proguard-unity.txt in consumerProguardFiles: the rules are appended there.
    /// </summary>
    public sealed class RewardrailAndroidBuild : IPostGenerateGradleAndroidProject
    {
        private const string Marker = "# Rewardrail Offerwall (Unity plugin)";

        private const string Rules = Marker + "\n" +
            "-keep class com.rewardrail.offerwall.Rewardrail { public *; }\n" +
            "-keep class com.rewardrail.offerwall.OfferwallConfig { public *; }\n" +
            "-keep class com.rewardrail.offerwall.OfferwallConfig$Builder { public *; }\n" +
            "-keep class com.rewardrail.offerwall.UserLink { public *; }\n" +
            "-keep class com.rewardrail.offerwall.RewardrailError { public *; }\n" +
            "-keep enum com.rewardrail.offerwall.RewardrailError$Code { *; }\n" +
            "-keep interface com.rewardrail.offerwall.OfferwallListener { *; }\n" +
            "-keep interface com.rewardrail.offerwall.InitListener { *; }\n";

        public int callbackOrder
        {
            get { return 100; }
        }

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            string file = Path.Combine(unityLibraryPath, "proguard-unity.txt");
            if (!File.Exists(file))
            {
                Debug.LogWarning("[Rewardrail] " + file + " not found. If you minify, add the keep rules from the plugin README to your Custom Proguard File.");
                return;
            }

            string text = File.ReadAllText(file);
            if (text.Contains(Marker)) return;
            File.WriteAllText(file, text.TrimEnd() + "\n\n" + Rules);
        }
    }
}
#endif
