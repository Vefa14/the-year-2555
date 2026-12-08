using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Erstellt das spielbare Programm in Builds/ – für macOS, Windows oder Linux.
    /// „Build“ wählt das System, auf dem der Editor gerade läuft.
    /// </summary>
    public static class BuildForge
    {
        public const string AppPath = "Builds/THE YEAR 2555.app";
        public const string WindowsPath = "Builds/Windows/THE YEAR 2555.exe";
        public const string LinuxPath = "Builds/Linux/THE YEAR 2555.x86_64";

        /// <summary>Baut für das System, auf dem der Editor läuft.</summary>
        [MenuItem("Y2555/Build (dieses System)")]
        public static void Build()
        {
            switch (Application.platform)
            {
                case RuntimePlatform.WindowsEditor: BuildWindows(); break;
                case RuntimePlatform.LinuxEditor: BuildLinux(); break;
                default: BuildMac(); break;
            }
        }

        [MenuItem("Y2555/macOS-Build")]
        public static void BuildMac()
        {
            SetMacArchitecture();
            Run(BuildTarget.StandaloneOSX, AppPath);
        }

        [MenuItem("Y2555/Windows-Build")]
        public static void BuildWindows() => Run(BuildTarget.StandaloneWindows64, WindowsPath);

        [MenuItem("Y2555/Linux-Build")]
        public static void BuildLinux() => Run(BuildTarget.StandaloneLinux64, LinuxPath);

        /// <summary>
        /// Auf Apple-Prozessoren nur für diese bauen (kleiner, schneller). Die Einstellung gehört zum macOS-Modul des Editors;
        /// unter Windows gibt es die Klasse nicht – deshalb per Reflexion, sonst ließe sich der Editor dort nicht kompilieren.
        /// </summary>
        static void SetMacArchitecture()
        {
            if (System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture != System.Runtime.InteropServices.Architecture.Arm64) return;
            foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType("UnityEditor.OSXStandalone.UserBuildSettings");
                var property = type?.GetProperty("architecture", BindingFlags.Public | BindingFlags.Static);
                if (property == null) continue;
                property.SetValue(null, UnityEditor.Build.OSArchitecture.ARM64);
                return;
            }
        }

        static void Run(BuildTarget target, string path)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            {
                Forge.Fail($"Für {target} fehlt das Build-Modul dieses Editors (im Unity Hub unter „Installs“ → „Add modules“ nachinstallieren).");
                return;
            }
            // Die Welt liegt nicht im Repository: Fehlt sie auf diesem Rechner, wird sie zuerst erzeugt.
            if (!Pipeline.WorldReady) Pipeline.Bootstrap();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            EditorBuildSettings.scenes = SectionForge.BuildSettingsScenes();
            var options = new BuildPlayerOptions
            {
                scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
                locationPathName = path,
                target = target,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var sum = report.summary;
            if (sum.result == BuildResult.Succeeded) Forge.Log($"Build fertig: {sum.totalSize / (1024 * 1024)} MB in {sum.totalTime.TotalSeconds:F0} s → {path}");
            else Forge.Fail($"Build fehlgeschlagen: {sum.result}, {sum.totalErrors} Fehler");
        }
    }
}
