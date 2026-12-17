using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Fangwood.Editor
{
    public static class WindowsPlayer
    {
        [MenuItem("Fangwood/Build Windows Player")]
        public static void Build()
        {
            const BuildTarget target = BuildTarget.StandaloneWindows64;
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new BuildFailedException("Install Windows Build Support for this Unity editor.");

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0 || scenes.Any(path => !File.Exists(path)))
                throw new BuildFailedException("Check the enabled scenes in Build Profiles.");

            string output = Path.GetFullPath("Builds/Windows/Fangwood Keep.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(scenes, output, target, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Windows build {report.summary.result} with {report.summary.totalErrors} errors.");
            Debug.Log($"Windows player ready at {output}");
        }
    }
}
