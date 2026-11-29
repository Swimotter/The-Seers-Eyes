using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using Debug = UnityEngine.Debug;


public class GitBuildVersion : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder => 0;

    private string originalBundleVersion;
    private int originalAndroidCode;
    private string originalIosBuild;

    public void OnPreprocessBuild(BuildReport report)
    {
        originalBundleVersion = PlayerSettings.bundleVersion;
        originalAndroidCode = PlayerSettings.Android.bundleVersionCode;
        originalIosBuild = PlayerSettings.iOS.buildNumber;

        int commitCount = GetGitCommitCount();
        if (commitCount <= 0)
        {
            Debug.LogWarning("[Build] Could not read Git commit count; keeping existing version.");
            return;
        }

        // Split base version and suffix
        string baseVersion = originalBundleVersion;
        string suffix = string.Empty;

        int dashIndex = baseVersion.IndexOf('-');
        if (dashIndex >= 0)
        {
            suffix = baseVersion[dashIndex..];
            baseVersion = baseVersion[..dashIndex];
        }

        // Use existing major and minor version then set patch version to commit numbere
        string[] parts = baseVersion.Split('.');
        string majorMinor = parts.Length >= 2 ? $"{parts}.{parts}" : "0.1";

        string finalVersion = $"{majorMinor}.{commitCount}{suffix}";

        PlayerSettings.bundleVersion = finalVersion;
        PlayerSettings.Android.bundleVersionCode = commitCount;
        PlayerSettings.iOS.buildNumber = commitCount.ToString();

        Debug.Log($"[Build] Building with version: {finalVersion}");
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        // Prevent project settings from updating
        if (!string.IsNullOrEmpty(originalBundleVersion))
        {
            PlayerSettings.bundleVersion = originalBundleVersion;
            PlayerSettings.Android.bundleVersionCode = originalAndroidCode;
            PlayerSettings.iOS.buildNumber = originalIosBuild;
        }
    }

    private int GetGitCommitCount()
    {
        try
        {
            var startInfo = new ProcessStartInfo("git", "rev-list --count HEAD")
            {
                WorkingDirectory = Directory.GetCurrentDirectory(),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo);
            if (process == null) return -1;

            string output = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();

            return process.ExitCode == 0 && int.TryParse(output, out int count) ? count : -1;
        }
        catch
        {
            return -1;
        }
    }
}
