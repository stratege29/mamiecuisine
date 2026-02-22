using UnityEditor;

/// <summary>
/// Configures Google iOS Resolver to use the correct CocoaPods from rbenv
/// and avoid the system Ruby 2.6 error.
/// </summary>
[InitializeOnLoad]
public static class IOSResolverConfig
{
    private const string PodToolPath = "/Users/arnaudkossea/.rbenv/shims/pod";

    static IOSResolverConfig()
    {
        // Tell iOS Resolver to use shell execution (picks up rbenv PATH)
        EditorPrefs.SetBool("Google.IOSResolver.PodToolExecutionViaShellEnabled", true);

        // Set the pod tool path explicitly
        EditorPrefs.SetString("Google.IOSResolver.PodToolPath", PodToolPath);

        // Use project-level integration (Xcode workspace), not the default
        // 0 = None, 1 = Xcode Workspace, 2 = Xcode Project
        EditorPrefs.SetInt("Google.IOSResolver.CocoapodsIntegrationMethodPref", 2);

        // Skip auto-install of cocoapods gem
        EditorPrefs.SetBool("Google.IOSResolver.AutoPodToolInstallInEditorEnabled", false);
    }
}
