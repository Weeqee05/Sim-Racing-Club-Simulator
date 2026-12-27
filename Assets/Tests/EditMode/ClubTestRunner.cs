using System;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Club.Tests
{
    // Explicit local request only. Never change a dirty scene or close the editor.
    [InitializeOnLoad, Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ClubTestRunner : ICallbacks
    {
        const string Request = "Logs/ClubTests.request";
        const string Phase = "ClubTestRunner.Stage";
        const string Last = "ClubTestRunner.Last";
        static double next;
        static ClubTestRunner()
        {
            TestRunnerApi.RegisterTestCallback(new ClubTestRunner());
            EditorApplication.update += Check;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                    SessionState.EraseString("Club.TemporarySlot");
            };
        }

        [MenuItem("Tools/Club/Play in temporary slot", true)]
        static bool CanPlayTemporary() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && !EditorApplication.isUpdating &&
            SessionState.GetString(Phase, "") == "" && SceneManager.sceneCount == 1 &&
            SceneManager.GetActiveScene().path == "Assets/Scenes/Club.unity" &&
            !SceneManager.GetActiveScene().isDirty;

        [MenuItem("Tools/Club/Play in temporary slot")]
        static void PlayTemporary()
        {
            if (!CanPlayTemporary()) return;
            Directory.CreateDirectory("Logs");
            SessionState.SetString("Club.TemporarySlot", Guid.NewGuid().ToString("N"));
            EditorApplication.EnterPlaymode();
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                    SessionState.EraseString("Club.TemporarySlot");
            };
        }

        [MenuItem("Tools/Club/Run all tests")]
        static void Run() => Publish(Request);

        internal static void Publish(string path)
        {
            string id = Guid.NewGuid().ToString("N");
            string temp = path + "." + id + ".tmp";
            try
            {
                File.WriteAllText(temp, id);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        internal static bool TryReadRequest(string path, out string id)
        {
            id = null;
            try
            {
                if (!File.Exists(path) || (DateTime.UtcNow - File.GetLastWriteTimeUtc(path)).TotalMinutes > 10)
                    return false;
                using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                using var reader = new StreamReader(input);
                string token = reader.ReadToEnd().Trim();
                if (!Guid.TryParseExact(token, "N", out var request)) return false;
                id = request.ToString("N");
                return true;
            }
            // A Windows writer may still hold the marker. Retry on the next tick.
            catch (IOException) { return false; }
        }

        static void Check()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 1;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode) return;
            string stage = SessionState.GetString(Phase, "");
            if (stage != "" && stage != "next") return;
            if (stage == "")
            {
                if (!TryReadRequest(Request, out string id) || SessionState.GetString(Last, "") == id) return;
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).isDirty) return;
                SessionState.SetString(Last, id);
            }
            var mode = stage == "" ? TestMode.EditMode : TestMode.PlayMode;
            SessionState.SetString(Phase, mode.ToString());
            Debug.Log("Club QA started " + mode);
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.Execute(new ExecutionSettings(new Filter {
                testMode = mode, assemblyNames = new [] { "Club." + mode }
            }));
        }

        public void RunFinished(ITestResultAdaptor results)
        {
            string stage = SessionState.GetString(Phase, "");
            if (stage != "EditMode" && stage != "PlayMode") return;
            SessionState.SetString(Phase, stage == "EditMode" ? "next" : "");
            next = EditorApplication.timeSinceStartup + 3;
            TestRunnerApi.SaveResultToFile(results, Path.GetFullPath("Logs/Club-" + stage + ".xml"));
            Debug.Log($"Club QA {stage}: {results.PassCount} passed, {results.FailCount} failed.");
        }
        public void RunStarted(ITestAdaptor tests) {}
        public void TestStarted(ITestAdaptor test) {}
        public void TestFinished(ITestResultAdaptor test) {}
    }
}
