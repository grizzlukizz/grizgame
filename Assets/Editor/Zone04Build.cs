using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Zone04.Editor
{
    public static class Zone04Build
    {
        [MenuItem("Zone 04/Build Windows x64")]
        public static void Windows()
        {
            Directory.CreateDirectory("Builds/Windows");
            NamedBuildTarget platform=NamedBuildTarget.Standalone;
            ManagedStrippingLevel previous=PlayerSettings.GetManagedStrippingLevel(platform);
            bool useStripping=previous==ManagedStrippingLevel.Disabled;
            if(useStripping) PlayerSettings.SetManagedStrippingLevel(platform,ManagedStrippingLevel.Minimal);
            try
            {
                BuildReport report=BuildPipeline.BuildPlayer(
                    new[] { "Assets/Scenes/Quarantine.unity" },
                    "Builds/Windows/Zone04.exe",
                    BuildTarget.StandaloneWindows64,
                    BuildOptions.CompressWithLz4HC);
                if(report.summary.result!=BuildResult.Succeeded)
                    throw new InvalidOperationException("Build failed: " + report.summary.result);
            }
            finally
            {
                if(useStripping) PlayerSettings.SetManagedStrippingLevel(platform,previous);
            }
        }
    }
}
