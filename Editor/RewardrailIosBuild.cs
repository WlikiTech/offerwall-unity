#if UNITY_IOS
using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace RewardrailOfferwall.Editor
{
    /// <summary>
    /// After Unity writes the Xcode project:
    /// <list type="number">
    /// <item>points the RewardrailOfferwall pod at its git repository (it is not on the CocoaPods trunk) in the Podfile
    /// EDM4U has just generated, before EDM4U runs pod install;</item>
    /// <item>sets iOS 14 as the minimum, a Swift version for the bridge, and Swift library embedding.</item>
    /// </list>
    /// </summary>
    public static class RewardrailIosBuild
    {
        /// <summary>The public CocoaPods source of the iOS SDK.</summary>
        public const string PodGitUrl = "https://github.com/WlikiTech/offerwall-ios.git";

        /// <summary>The iOS SDK version (git tag) this plugin version is built for.</summary>
        public const string PodTag = "0.1.0";

        /// <summary>
        /// Set this environment variable to a folder holding RewardrailOfferwall.podspec (for example sdk/ios of the
        /// Rewardrail repository) to build against a local copy instead of the git repository.
        /// </summary>
        public const string LocalPodPathVariable = "REWARDRAIL_IOS_POD_PATH";

        private const string MinimumIos = "14.0";

        // EDM4U (IOSResolver): BUILD_ORDER_GEN_PODFILE = 40, BUILD_ORDER_INSTALL_PODS = 50.
        [PostProcessBuild(45)]
        public static void OnPostProcessBuild(BuildTarget target, string buildPath)
        {
            if (target != BuildTarget.iOS) return;
            PatchPodfile(buildPath);
            PatchXcodeProject(buildPath);
        }

        private static void PatchPodfile(string buildPath)
        {
            string podfile = Path.Combine(buildPath, "Podfile");
            if (!File.Exists(podfile))
            {
                Debug.Log("[Rewardrail] No Podfile in the Xcode project (EDM4U not installed?). Add the RewardrailOfferwall pod yourself: see the plugin README, \"Without EDM4U\".");
                return;
            }

            string text = File.ReadAllText(podfile);
            Regex line = new Regex(@"pod\s+'RewardrailOfferwall'(\s*,\s*'[^']*')?(?<rest>[^\r\n]*)");
            Match match = line.Match(text);
            if (!match.Success) return;
            string rest = match.Groups["rest"].Value;
            if (rest.Contains(":git") || rest.Contains(":path")) return;   // already pointed somewhere by the game

            string localPath = Environment.GetEnvironmentVariable(LocalPodPathVariable);
            string source = string.IsNullOrEmpty(localPath)
                ? string.Format(":git => '{0}', :tag => '{1}'", PodGitUrl, PodTag)
                : string.Format(":path => '{0}'", Path.GetFullPath(localPath));

            string replacement = "pod 'RewardrailOfferwall', " + source + rest;
            File.WriteAllText(podfile, text.Substring(0, match.Index) + replacement + text.Substring(match.Index + match.Length));
            Debug.Log("[Rewardrail] Podfile: " + replacement.Trim());
        }

        private static void PatchXcodeProject(string buildPath)
        {
            string projectPath = PBXProject.GetPBXProjectPath(buildPath);
            PBXProject project = new PBXProject();
            project.ReadFromFile(projectPath);

            string main = project.GetUnityMainTargetGuid();
            string framework = project.GetUnityFrameworkTargetGuid();

            foreach (string target in new[] { main, framework })
            {
                string current = project.GetBuildPropertyForAnyConfig(target, "IPHONEOS_DEPLOYMENT_TARGET");
                if (IsBelow(current, MinimumIos))
                {
                    project.SetBuildProperty(target, "IPHONEOS_DEPLOYMENT_TARGET", MinimumIos);
                }
            }

            // RewardrailUnityBridge.swift is compiled into UnityFramework.
            if (string.IsNullOrEmpty(project.GetBuildPropertyForAnyConfig(framework, "SWIFT_VERSION")))
            {
                project.SetBuildProperty(framework, "SWIFT_VERSION", "5.0");
            }
            project.SetBuildProperty(framework, "CLANG_ENABLE_MODULES", "YES");
            project.SetBuildProperty(framework, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "NO");
            project.SetBuildProperty(main, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "YES");

            project.WriteToFile(projectPath);
        }

        private static bool IsBelow(string version, string minimum)
        {
            Version parsed;
            if (string.IsNullOrEmpty(version) || !Version.TryParse(version.Contains(".") ? version : version + ".0", out parsed))
            {
                return true;
            }
            return parsed < Version.Parse(minimum);
        }
    }
}
#endif
