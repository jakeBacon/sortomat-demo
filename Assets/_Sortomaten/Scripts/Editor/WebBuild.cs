using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Sortomaten.EditorTools
{
    /// <summary>
    /// Bygger demoen som WebGL, det eneste build-mål. Menu: Sortomaten › Byg WebGL.
    /// Kan også køres fra kommandolinjen: -executeMethod Sortomaten.EditorTools.WebBuild.Build
    /// </summary>
    public static class WebBuild
    {
        public const string OutputPath = "Builds/WebGL";

        [MenuItem("Sortomaten/Indstil WebGL")]
        public static string Configure()
        {
            var target = NamedBuildTarget.WebGL;
            PlayerSettings.productName = "Sortomaten";
            PlayerSettings.WebGL.template = "PROJECT:Sortomaten";
            // Brotli er mindst. Decompression Fallback gør, at buildet også virker fra en simpel
            // statisk server uden Content-Encoding-headers, fx under mødet.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
            return Info();
        }

        public static string Info()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Aktivt mål: " + EditorUserBuildSettings.activeBuildTarget);
            sb.AppendLine("Produkt: " + PlayerSettings.productName + " / " + PlayerSettings.companyName);
            sb.AppendLine("Skabelon: " + PlayerSettings.WebGL.template);
            sb.AppendLine("Komprimering: " + PlayerSettings.WebGL.compressionFormat + ", fallback " + PlayerSettings.WebGL.decompressionFallback);
            sb.AppendLine("Stripping: " + PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL));
            sb.AppendLine("Scener: " + string.Join(", ", EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path)));
            return sb.ToString();
        }

        [MenuItem("Sortomaten/Byg WebGL")]
        public static string Build()
        {
            Configure();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };

            var started = DateTime.Now;
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            var sb = new StringBuilder();
            sb.AppendLine($"Resultat: {summary.result} på {(DateTime.Now - started).TotalSeconds:F0} s");
            sb.AppendLine($"Fejl: {summary.totalErrors}, advarsler: {summary.totalWarnings}");
            if (summary.result == BuildResult.Succeeded && Directory.Exists(OutputPath))
            {
                long total = 0;
                foreach (var file in Directory.GetFiles(OutputPath, "*", SearchOption.AllDirectories))
                {
                    var size = new FileInfo(file).Length;
                    total += size;
                    if (file.Contains("/Build/"))
                        sb.AppendLine($"  {Path.GetFileName(file)}: {size / 1024f / 1024f:F2} MB");
                }

                sb.AppendLine($"Samlet: {total / 1024f / 1024f:F2} MB i {OutputPath}");
            }

            foreach (var step in report.steps)
            {
                foreach (var m in step.messages)
                {
                    if (m.type == LogType.Error || m.type == LogType.Exception)
                        sb.AppendLine("  FEJL: " + m.content);
                }
            }

            return sb.ToString();
        }
    }
}
