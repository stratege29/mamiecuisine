using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.Diagnostics;
using System.IO;

public static class iOSBuildRunner
{
    private const string TeamId = "4Q2F7Q49C5";
    private const string BundleId = "com.ultimesgriots.mamiecuisine";
    private const string BuildFolder = "Builds/iOS";

    [MenuItem("Build/iOS - Build and Run on Device %&i")]
    public static void BuildAndRuniOS()
    {
        // Ensure scenes are set
        var scenes = GetBuildScenes();
        if (scenes.Length == 0)
        {
            UnityEngine.Debug.LogError("[iOS Build] No enabled scenes in Build Settings. Add scenes first.");
            return;
        }
        UnityEngine.Debug.Log($"[iOS Build] Building {scenes.Length} scene(s): {string.Join(", ", scenes)}");

        // Configure iOS settings
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, BundleId);
        PlayerSettings.iOS.appleEnableAutomaticSigning = true;
        PlayerSettings.iOS.appleDeveloperTeamID = TeamId;
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;

        // Build path - wipe to force a clean Replace build (avoids 'level0 corrupted' from stale Data/)
        string buildPath = Path.Combine(Directory.GetCurrentDirectory(), BuildFolder);
        if (Directory.Exists(buildPath))
        {
            UnityEngine.Debug.Log($"[iOS Build] Cleaning previous build folder: {buildPath}");
            try { Directory.Delete(buildPath, true); }
            catch (System.Exception e) { UnityEngine.Debug.LogWarning($"[iOS Build] Could not fully clean build folder: {e.Message}"); }
        }
        Directory.CreateDirectory(buildPath);

        var buildOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = buildPath,
            target = BuildTarget.iOS,
            options = BuildOptions.None
        };

        UnityEngine.Debug.Log($"[iOS Build] Starting build with {scenes.Length} scene(s)...");
        UnityEngine.Debug.Log($"[iOS Build] Team ID: {TeamId}");
        UnityEngine.Debug.Log($"[iOS Build] Output: {buildPath}");

        BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            UnityEngine.Debug.Log($"[iOS Build] Build succeeded! Size: {summary.totalSize / (1024 * 1024)} MB, Time: {summary.totalTime}");
            UnityEngine.Debug.Log("[iOS Build] Opening Xcode project and deploying to device...");
            OpenXcodeAndRun(buildPath);
        }
        else
        {
            UnityEngine.Debug.LogError($"[iOS Build] Build failed: {summary.result} ({summary.totalErrors} error(s))");
        }
    }

    [MenuItem("Build/iOS - Open Xcode Workspace")]
    public static void OpenXcodeProject()
    {
        string buildPath = Path.Combine(Directory.GetCurrentDirectory(), BuildFolder);
        string xcodeWorkspace = Path.Combine(buildPath, "Unity-iPhone.xcworkspace");
        string xcodeProj = Path.Combine(buildPath, "Unity-iPhone.xcodeproj");

        // Prefer workspace (post-pod install) over project
        string pathToOpen = Directory.Exists(xcodeWorkspace) ? xcodeWorkspace : xcodeProj;

        if (!Directory.Exists(pathToOpen))
        {
            UnityEngine.Debug.LogError($"[iOS Build] Xcode project not found at {pathToOpen}. Build first.");
            return;
        }

        UnityEngine.Debug.Log($"[iOS Build] Opening {Path.GetFileName(pathToOpen)}...");
        Process.Start("open", $"\"{pathToOpen}\"");
    }

    [MenuItem("Build/iOS - Deploy to Device (xcodebuild)")]
    public static void DeployToDevice()
    {
        string buildPath = Path.Combine(Directory.GetCurrentDirectory(), BuildFolder);
        RunXcodeBuild(buildPath);
    }

    private static void OpenXcodeAndRun(string buildPath)
    {
        string xcodeProj = Path.Combine(buildPath, "Unity-iPhone.xcodeproj");

        if (!Directory.Exists(xcodeProj))
        {
            UnityEngine.Debug.LogError("[iOS Build] Xcode project not found after build.");
            return;
        }

        // Run pod install + open Xcode workspace. Do NOT run xcodebuild here:
        // it would lock DerivedData/build.db and clash when the user clicks Run in Xcode
        // ("unable to attach DB ... database is locked"). User clicks Run manually in Xcode.
        string script = $@"export LANG=en_US.UTF-8; export LC_ALL=en_US.UTF-8; cd ""{buildPath}"" && echo ""[iOS Build] Running pod install..."" && /opt/homebrew/bin/pod install 2>&1 | tail -10 && echo ""[iOS Build] Opening Xcode workspace - click Run (Cmd+R) to deploy to device."" && open Unity-iPhone.xcworkspace";

        var psi = new ProcessStartInfo
        {
            FileName = "/bin/bash",
            Arguments = $"-c \"{script.Replace("\"", "\\\"")}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        var process = new Process { StartInfo = psi };
        process.OutputDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) UnityEngine.Debug.Log($"[iOS Build] {e.Data}"); };
        process.ErrorDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) UnityEngine.Debug.LogWarning($"[iOS Build] {e.Data}"); };
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
    }

    private static void RunXcodeBuild(string buildPath)
    {
        string script = $@"export LANG=en_US.UTF-8; export LC_ALL=en_US.UTF-8; cd ""{buildPath}"" && echo ""[iOS Build] Running pod install..."" && /opt/homebrew/bin/pod install 2>&1 | tail -10 && echo ""[iOS Build] Resolving SPM package dependencies..."" && xcodebuild -resolvePackageDependencies -workspace Unity-iPhone.xcworkspace -scheme Unity-iPhone DEVELOPMENT_TEAM={TeamId} 2>&1 | tail -5 && echo ""[iOS Build] Building with xcodebuild (workspace)..."" && xcodebuild -workspace Unity-iPhone.xcworkspace -scheme Unity-iPhone -destination 'generic/platform=iOS' -allowProvisioningUpdates DEVELOPMENT_TEAM={TeamId} CODE_SIGN_IDENTITY=""Apple Development"" CODE_SIGN_STYLE=Automatic build 2>&1 | tail -30 && echo ""[iOS Build] Build succeeded. Opening Xcode..."" && open Unity-iPhone.xcworkspace || (echo ""[iOS Build] xcodebuild failed. Opening Xcode for manual build..."" && open Unity-iPhone.xcworkspace)";

        var psi = new ProcessStartInfo
        {
            FileName = "/bin/bash",
            Arguments = $"-c \"{script.Replace("\"", "\\\"")}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        UnityEngine.Debug.Log("[iOS Build] Launching xcodebuild... (check Console for progress)");

        var process = new Process { StartInfo = psi };
        process.OutputDataReceived += (s, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
                UnityEngine.Debug.Log($"[xcodebuild] {e.Data}");
        };
        process.ErrorDataReceived += (s, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
                UnityEngine.Debug.LogWarning($"[xcodebuild] {e.Data}");
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
    }

    private static string[] GetBuildScenes()
    {
        var scenes = new System.Collections.Generic.List<string>();
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled)
                scenes.Add(scene.path);
        }
        return scenes.ToArray();
    }
}
