using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PulseDrift.Editor
{
    /// <summary>
    /// Builds PULSE DRIFT for WebGL directly into docs/ for zero-config GitHub Pages hosting
    /// (iPhone Safari + desktop browsers), with Gzip + Decompression Fallback and mobile viewport wrapper.
    /// </summary>
    public static class PulseDriftWebBuilder
    {
        private const string OutputDir = "docs";
        private const string ScenePath = "Assets/Scenes/PulseDrift.unity";

        [MenuItem("PulseDrift/Build WebGL (GitHub Pages docs/)")]
        public static string BuildWebGL()
        {
            // Configure WebGL settings for GitHub Pages + iPhone Safari compatibility
            PlayerSettings.companyName = "PulseDrift";
            PlayerSettings.productName = "PULSE DRIFT";
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
            PlayerSettings.WebGL.template = "APPLICATION:Minimal";
            PlayerSettings.WebGL.nameFilesAsHashes = false;

            if (Directory.Exists(OutputDir))
                Directory.Delete(OutputDir, true);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"WebGL build failed: {report.summary.result} (errors={report.summary.totalErrors})");
            }

            WriteMobileFullscreenIndexHtml(OutputDir);
            return $"WebGL build succeeded: {Path.GetFullPath(OutputDir)} ({report.summary.totalSize / (1024 * 1024)} MB)";
        }

        private static void WriteMobileFullscreenIndexHtml(string outputDir)
        {
            string buildDir = Path.Combine(outputDir, "Build");
            if (!Directory.Exists(buildDir)) return;

            string loader = FindFile(buildDir, "*.loader.js");
            string data = FindFile(buildDir, "*.data*");
            string framework = FindFile(buildDir, "*.framework.js*");
            string wasm = FindFile(buildDir, "*.wasm*");

            if (string.IsNullOrEmpty(loader) || string.IsNullOrEmpty(data) ||
                string.IsNullOrEmpty(framework) || string.IsNullOrEmpty(wasm))
                return;

            string html = $@"<!DOCTYPE html>
<html lang=""ja"">
<head>
  <meta charset=""utf-8"">
  <meta name=""viewport"" content=""width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no, viewport-fit=cover"">
  <meta name=""apple-mobile-web-app-capable"" content=""yes"">
  <meta name=""apple-mobile-web-app-status-bar-style"" content=""black-translucent"">
  <title>PULSE DRIFT</title>
  <style>
    html, body {{
      margin: 0; padding: 0; width: 100%; height: 100%;
      overflow: hidden; background: #070614;
      touch-action: none; -webkit-user-select: none; user-select: none;
      font-family: -apple-system, BlinkMacSystemFont, 'Hiragino Sans', sans-serif;
    }}
    #unity-canvas {{
      width: 100vw; height: 100vh; height: 100dvh; display: block;
      background: #070614; touch-action: none;
    }}
    #loading-overlay {{
      position: fixed; inset: 0; display: flex; flex-direction: column;
      align-items: center; justify-content: center; background: #070614; color: #00f0ff;
      z-index: 10; transition: opacity 0.35s ease;
    }}
    #loading-title {{
      font-size: 36px; font-weight: 900; font-style: italic; letter-spacing: 3px;
      text-shadow: 0 0 18px rgba(0,240,255,0.75); margin-bottom: 18px;
    }}
    #loading-bar-bg {{
      width: 240px; height: 10px; border-radius: 999px; background: rgba(255,255,255,0.12); overflow: hidden;
    }}
    #loading-bar-fill {{
      width: 0%; height: 100%; background: linear-gradient(90deg, #00f0ff, #00ff9d); transition: width 0.15s;
    }}
    #loading-pct {{ margin-top: 10px; font-size: 13px; color: #e2e8f0; letter-spacing: 1px; }}
  </style>
</head>
<body>
  <div id=""loading-overlay"">
    <div id=""loading-title"">PULSE DRIFT</div>
    <div id=""loading-bar-bg""><div id=""loading-bar-fill""></div></div>
    <div id=""loading-pct"">LOADING... 0%</div>
  </div>
  <canvas id=""unity-canvas"" tabindex=""-1""></canvas>
  <script src=""Build/{loader}""></script>
  <script>
    const canvas = document.querySelector('#unity-canvas');
    const fill = document.querySelector('#loading-bar-fill');
    const pct = document.querySelector('#loading-pct');
    const overlay = document.querySelector('#loading-overlay');
    createUnityInstance(canvas, {{
      dataUrl: 'Build/{data}',
      frameworkUrl: 'Build/{framework}',
      codeUrl: 'Build/{wasm}',
      streamingAssetsUrl: 'StreamingAssets',
      companyName: 'PulseDrift',
      productName: 'PULSE DRIFT',
      productVersion: '1.0',
      devicePixelRatio: Math.min(window.devicePixelRatio || 1, 2)
    }}, (progress) => {{
      const p = Math.round(progress * 100);
      fill.style.width = p + '%';
      pct.textContent = 'LOADING... ' + p + '%';
    }}).then(() => {{
      overlay.style.opacity = '0';
      setTimeout(() => overlay.remove(), 400);
    }}).catch((err) => {{
      pct.textContent = 'ERROR: ' + err;
    }});
  </script>
</body>
</html>";
            File.WriteAllText(Path.Combine(outputDir, "index.html"), html);
        }

        private static string FindFile(string dir, string pattern)
        {
            var files = Directory.GetFiles(dir, pattern);
            return files.Length > 0 ? Path.GetFileName(files[0]) : null;
        }
    }
}
