using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Kaos.EditorTools
{
    /// <summary>
    /// Tek tıkla Windows derlemesi (Aşama D): KAOS > Derleme menüsü. Tam sürüm ve demo aynı projeden alınır; demo "KAOS_DEMO"
    /// derleme simgesiyle derlenir (4 mini oyun, en fazla 5 tur, maç sonu istek listesi çağrısı). Çıktı proje kökündeki Build/ klasörüne
    /// gider (git'e girmez). Sahne listesi Build Settings'teki açık sahnelerdir.
    /// </summary>
    public static class KaosBuildMenu
    {
        [MenuItem("KAOS/Derleme/Windows Tam Sürüm")]
        public static void BuildFull() => Build("Full", "HurlyBurly", demo: false);

        [MenuItem("KAOS/Derleme/Windows Demo")]
        public static void BuildDemo() => Build("Demo", "HurlyBurlyDemo", demo: true);

        private static void Build(string folder, string exeName, bool demo)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            string output = Path.Combine("Build", "Windows", folder, exeName + ".exe");
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
                extraScriptingDefines = demo ? new[] { "KAOS_DEMO" } : new string[0],
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Derleme] {folder} hazır: {Path.GetFullPath(output)} ({report.summary.totalSize / (1024 * 1024)} MB)");
                EditorUtility.RevealInFinder(output);
            }
            else
            {
                Debug.LogError($"[Derleme] {folder} başarısız: {report.summary.result} ({report.summary.totalErrors} hata)");
            }
        }
    }
}
