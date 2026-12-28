using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace NetworkingNotes.GalleryTools
{
    /// <summary>
    /// Saves the screenshots and menu thumbnails of the gallery from a normal (not batch mode) editor:
    /// Unity -projectPath Project -executeMethod NetworkingNotes.GalleryTools.GalleryScreenshots.CaptureAll [-demos 06,14]
    /// The editor exits when done, with a non-zero code after any exception.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class GalleryScreenshots
    {
        private const string Thumbnails = "Assets/NetworkingNotes/_Common/Resources/MenuThumbs";

        private static Stack<IEnumerator> running;
        private static bool failed;
        private static double deadline;

        public static void CaptureAll()
        {
            Application.logMessageReceived += OnLog;
            deadline = EditorApplication.timeSinceStartup + 900;
            running = new Stack<IEnumerator>();
            running.Push(Run());
            EditorApplication.update += Step;
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception) failed = true;
        }

        private static void Step()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Screenshots took too long");
                if (EditorApplication.isPlaying) EditorApplication.QueuePlayerLoopUpdate();
                IEnumerator current = running.Peek();
                if (current.MoveNext())
                {
                    if (current.Current is IEnumerator nested) running.Push(nested);
                    return;
                }
                running.Pop();
                if (running.Count == 0) Finish();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                failed = true;
                Finish();
            }
        }

        private static void Finish()
        {
            EditorApplication.update -= Step;
            EditorApplication.Exit(failed ? 1 : 0);
        }

        private static IEnumerator Run()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-demos");
            string[] wanted = index >= 0 && index + 1 < args.Length ? args[index + 1].Split(',') : null;

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/screenshots"));
            Directory.CreateDirectory(folder);
            Directory.CreateDirectory(Thumbnails);
            List<string> demos = EditorBuildSettings.scenes.Skip(1)
                .Select(scene => Path.GetFileNameWithoutExtension(scene.path))
                .Where(name => wanted == null || wanted.Any(number => name.StartsWith(number + "_")))
                .ToList();

            EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path);
            PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
            PlayModeWindow.SetCustomRenderingResolution(1600, 900, "Gallery");

            yield return EnterPlayMode();
            foreach (string name in demos)
                yield return CaptureDemo(name, folder);
            yield return ExitPlayMode();

            AssetDatabase.Refresh();
            foreach (string name in demos) ImportThumbnail(Thumbnails + "/" + name + ".jpg");

            yield return EnterPlayMode();
            yield return Wait(1f);
            yield return Capture(folder + "/00_Menu.jpg");
            yield return ExitPlayMode();
        }

        private static IEnumerator CaptureDemo(string name, string folder)
        {
            SceneManager.LoadScene(name);
            yield return Wait(1f);
            var demo = Object.FindAnyObjectByType<DemoBase>();
            // Without first, so that the second shot shows the numbers of both modes
            var modes = demo.Describe().Without != null ? new[] { DemoMode.Without, DemoMode.With } : new[] { DemoMode.With };
            foreach (DemoMode mode in modes)
            {
                demo.SetMode(mode);
                yield return Wait(0.5f);
                demo.RunShowcase();
                yield return Wait(3f);
                yield return Capture(folder + "/" + name + (mode == DemoMode.With ? "_with.jpg" : "_without.jpg"));
            }

            demo.ShowColumns(false);
            var target = new RenderTexture(480, 270, 24);
            Camera camera = Camera.main;
            camera.targetTexture = target;
            yield return Wait(0.5f);
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            File.WriteAllBytes(Thumbnails + "/" + name + ".jpg", image.EncodeToJPG(90));
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.Destroy(image);
            Object.Destroy(target);
        }

        private static void ImportThumbnail(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            // The default would stretch 480x270 to a power of two
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        private static IEnumerator EnterPlayMode()
        {
            EditorApplication.EnterPlaymode();
            while (!EditorApplication.isPlaying) yield return null;
            Application.runInBackground = true;
            yield return Wait(1f);
        }

        private static IEnumerator ExitPlayMode()
        {
            EditorApplication.ExitPlaymode();
            while (EditorApplication.isPlayingOrWillChangePlaymode) yield return null;
            yield return Wait(0.5f);
        }

        private static IEnumerator Wait(float seconds)
        {
            double until = EditorApplication.timeSinceStartup + seconds;
            while (EditorApplication.timeSinceStartup < until) yield return null;
        }

        private static IEnumerator Capture(string path)
        {
            // ScreenCapture only writes PNG
            string png = path + ".png";
            File.Delete(png);
            ScreenCapture.CaptureScreenshot(png);
            while (!File.Exists(png)) yield return null;
            yield return Wait(0.3f);
            var image = new Texture2D(2, 2);
            image.LoadImage(File.ReadAllBytes(png));
            File.WriteAllBytes(path, image.EncodeToJPG(90));
            Object.Destroy(image);
            File.Delete(png);
        }
    }
}
