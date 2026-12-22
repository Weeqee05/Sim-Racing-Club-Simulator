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
        }

        [MenuItem("Tools/Club/Run all tests")]
        static void Run() => File.WriteAllText(Request, Guid.NewGuid().ToString("N"));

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
                if (!File.Exists(Request) || (DateTime.UtcNow - File.GetLastWriteTimeUtc(Request)).TotalMinutes > 10) return;
                string id = File.ReadAllText(Request).Trim();
                if (id.Length == 0 || SessionState.GetString(Last, "") == id) return;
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
