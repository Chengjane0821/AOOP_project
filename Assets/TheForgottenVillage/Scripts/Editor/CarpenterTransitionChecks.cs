using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;

namespace ForgottenVillage.Editor {
    /// <summary>Opt-in checks against the saved village and its original XR rig.</summary>
    [InitializeOnLoad]
    public static class CarpenterTransitionChecks {
        const string RequestPath = "Verification/carpenter-transition.request";
        const string ResultPath = "Verification/carpenter-transition-playmode.txt";
        const string StateKey = "CARPENTER_TRANSITION_";
        static readonly StringBuilder report = new StringBuilder();
        static readonly List<string> errors = new List<string>();
        static IEnumerator routine;
        static int frame = -1;
        static double deadline;
        static TestRunnerApi testRunner;

        [Serializable]
        sealed class SceneSnapshot {
            public string[] paths;
            public bool[] loaded;
            public bool[] active;
        }

        static CarpenterTransitionChecks() {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            Application.logMessageReceived += Log;
            InstallIsolatedSave();
        }

        // Enter Play Mode may reload managed statics before scene Awake/Start runs.
        [InitializeOnEnterPlayMode]
        static void BeforePlay(EnterPlayModeOptions options) { InstallIsolatedSave(); }

        static void InstallIsolatedSave() {
            if (SessionState.GetString(StateKey + "MODE", "") == "test")
                VillageStorage.overridePath = SessionState.GetString(StateKey + "SAVE", "");
        }

        static void Log(string message, string trace, LogType type) {
            if (SessionState.GetString(StateKey + "MODE", "") == "test" &&
                (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                errors.Add(message + "\n" + trace);
        }

        [MenuItem("Forgotten Village/Test Carpenter scene transitions")]
        public static void RequestPlay() { StartRequest("test"); }

        [MenuItem("Forgotten Village/Test player locomotion guards")]
        public static void RequestEditTests() { StartRequest("edit-tests"); }

        static void CaptureEditorState(string mode) {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                SessionState.GetString(StateKey + "MODE", "") != "")
                throw new InvalidOperationException("Finish the active Play Mode or regression run first.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty || string.IsNullOrEmpty(scene.path))
                    throw new InvalidOperationException("Save or close unsaved scenes before running Carpenter checks: " + scene.name);
            }
            var snapshot = new SceneSnapshot {
                paths = setup.Select(s => s.path).ToArray(),
                loaded = setup.Select(s => s.isLoaded).ToArray(),
                active = setup.Select(s => s.isActive).ToArray()
            };
            SessionState.SetString(StateKey + "SCENES", JsonUtility.ToJson(snapshot));
            SessionState.SetBool(StateKey + "OVERRIDE_NULL", VillageStorage.overridePath == null);
            SessionState.SetString(StateKey + "PREVIOUS_OVERRIDE", VillageStorage.overridePath ?? "");
            SessionState.SetBool(StateKey + "COMPLETED", false);
            SessionState.SetString(StateKey + "MODE", mode);
        }

        static void StartRequest(string command) {
            Directory.CreateDirectory("Verification");
            bool captured = false;
            try {
                if (command != "test" && command != "edit-tests")
                    throw new ArgumentException("Expected 'test' or 'edit-tests'; received: " + command);
                CaptureEditorState(command);
                captured = true;
                report.Clear(); errors.Clear(); frame = -1;
                if (command == "edit-tests") {
                    testRunner = ScriptableObject.CreateInstance<TestRunnerApi>();
                    testRunner.RegisterCallbacks(new TestResults());
                    testRunner.Execute(new ExecutionSettings(new Filter {
                        testMode = TestMode.EditMode,
                        testNames = new[] { "ForgottenVillage.Tests.VillagePlayerLocomotionTests" }
                    }));
                    return;
                }
                Directory.CreateDirectory("Temp");
                SessionState.SetString(StateKey + "SAVE", Path.GetFullPath("Temp/carpenter-transition-" + Guid.NewGuid().ToString("N") + ".json"));
                InstallIsolatedSave();
                EditorSceneManager.OpenScene("Assets/Scenes/rpgpp_lt_scene_1.0.unity");
                SessionState.SetBool(StateKey + "PENDING", true);
                EditorApplication.isPlaying = true;
            } catch (Exception error) {
                File.WriteAllText(command == "edit-tests" ? "Verification/carpenter-transition-editmode.txt" : ResultPath,
                    "FAIL: Request was not started. " + error + "\n");
                if (captured && !EditorApplication.isPlayingOrWillChangePlaymode)
                    RestoreEditorState();
            }
        }

        static void Tick() {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string mode = SessionState.GetString(StateKey + "MODE", "");
            if (!EditorApplication.isPlayingOrWillChangePlaymode && mode == "test") {
                if (!SessionState.GetBool(StateKey + "COMPLETED", false))
                    File.AppendAllText(ResultPath, "FAIL: Play Mode ended before the checks completed.\n");
                RestoreEditorState();
                return;
            }
            if (mode == "" && !EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(RequestPath)) {
                string command = File.ReadAllText(RequestPath).Trim();
                File.Delete(RequestPath);
                StartRequest(command);
                return;
            }
            if (mode != "test" || !EditorApplication.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            if (SessionState.GetBool(StateKey + "PENDING", false) && Time.frameCount > 12) {
                SessionState.SetBool(StateKey + "PENDING", false);
                report.AppendLine("Carpenter transition regression / " + DateTime.UtcNow.ToString("O"));
                report.AppendLine("Fixture: saved village, actual persistent XR rig, isolated Temp save; desktop and simulated XR.");
                routine = Run(); deadline = EditorApplication.timeSinceStartup + 180;
            }
            if (routine == null) return;
            if (EditorApplication.timeSinceStartup > deadline) { Finish(new TimeoutException("Carpenter checks exceeded 180 seconds.")); return; }
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            try { if (!routine.MoveNext()) Finish(null); }
            catch (Exception error) { Finish(error); }
        }

        static void PlayModeChanged(PlayModeStateChange state) {
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetString(StateKey + "MODE", "") == "test")
                EditorApplication.delayCall += RestoreEditorState;
        }

        static void RestoreEditorState() {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetString(StateKey + "MODE", "") == "") return;
            string json = SessionState.GetString(StateKey + "SCENES", "");
            VillageStorage.overridePath = SessionState.GetBool(StateKey + "OVERRIDE_NULL", true)
                ? null : SessionState.GetString(StateKey + "PREVIOUS_OVERRIDE", "");
            SessionState.SetString(StateKey + "MODE", "");
            SessionState.SetBool(StateKey + "PENDING", false);
            routine = null;
            if (string.IsNullOrEmpty(json)) return;
            var snapshot = JsonUtility.FromJson<SceneSnapshot>(json);
            var setup = snapshot.paths.Select((path, i) => new SceneSetup {
                path = path, isLoaded = snapshot.loaded[i], isActive = snapshot.active[i]
            }).ToArray();
            EditorSceneManager.RestoreSceneManagerSetup(setup);
        }

        static void Finish(Exception error) {
            report.AppendLine(error == null && errors.Count == 0 ? "PASS: Carpenter transitions completed" : "FAIL: " + (error == null ? "Runtime errors captured" : error.ToString()));
            foreach (var item in errors) report.AppendLine("Runtime error: " + item);
            report.AppendLine("Scope: physics and scene lifecycle with fixed simulated head pose; physical headset/controller tracking remains unverified.");
            File.WriteAllText(ResultPath, report.ToString());
            routine = null;
            SessionState.SetBool(StateKey + "COMPLETED", true);
            Time.timeScale = 1;
            EditorApplication.isPlaying = false;
        }

        sealed class TestResults : ICallbacks {
            public void RunStarted(ITestAdaptor tests) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
            public void RunFinished(ITestResultAdaptor result) {
                TestRunnerApi.SaveResultToFile(result, "Verification/carpenter-transition-editmode.xml");
                File.WriteAllText("Verification/carpenter-transition-editmode.txt",
                    (result.FailCount == 0 && result.PassCount > 0 ? "PASS" : "FAIL") +
                    $": Passed {result.PassCount}; failed {result.FailCount}; skipped {result.SkipCount}\n{result.ResultState}\n");
                SessionState.SetBool(StateKey + "COMPLETED", true);
                EditorApplication.delayCall += () => {
                    if (testRunner) UnityEngine.Object.DestroyImmediate(testRunner);
                    testRunner = null;
                    RestoreEditorState();
                };
            }
        }

        static void Check(bool value, string message) {
            if (!value) throw new Exception(message);
            report.AppendLine("PASS: " + message);
            File.WriteAllText("Verification/carpenter-transition-progress.txt", report.ToString());
        }

        static IEnumerable<object> Wait(float seconds) {
            double end = Time.realtimeSinceStartupAsDouble + seconds;
            while (Time.realtimeSinceStartupAsDouble < end) yield return null;
        }

        static IEnumerable<object> Transition(VillageGame game) {
            double end = Time.realtimeSinceStartupAsDouble + 30;
            do {
                if (Time.realtimeSinceStartupAsDouble > end) throw new TimeoutException("House load/unload timed out.");
                yield return null;
            } while (game.transitions.Busy);
        }

        static Vector3 Feet(VillagePlayer player) => player.IsVR
            ? player.origin.Camera.transform.position - Vector3.up * player.origin.CameraInOriginSpaceHeight
            : player.transform.position;

        static void ConfigureMode(VillagePlayer player, bool vr) {
            player.xrRig.SetActive(false);
            foreach (var behaviour in player.xrRig.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour && behaviour.GetType().Name == "TrackedPoseDriver") behaviour.enabled = false;
            typeof(VillagePlayer).GetProperty("IsVR").SetValue(player, vr);
            player.desktopCamera.gameObject.SetActive(!vr);
            player.body.enabled = !vr;
            player.xrRig.SetActive(vr);
            if (vr) {
                player.origin.CameraFloorOffsetObject.transform.localPosition = Vector3.zero;
                player.origin.Camera.transform.localPosition = new Vector3(.23f, 1.65f, -.14f);
                player.origin.Camera.transform.localRotation = Quaternion.identity;
                foreach (var gravity in player.xrRig.GetComponentsInChildren<GravityProvider>(true)) {
                    gravity.useGravity = true;
                    gravity.ResetFallForce();
                    gravity.enabled = true;
                }
            }
        }

        static void FloorSupports(ActiveWorkshopRun run, Vector3 feet) {
            var floor = run.GetComponentsInChildren<Collider>().SingleOrDefault(c => c.name == "Floor" && c.enabled && !c.isTrigger);
            Check(floor && floor.gameObject.scene == run.gameObject.scene, "Shed owns an enabled solid floor in the Carpenter scene");
            Check(floor.Raycast(new Ray(feet + Vector3.up * .3f, Vector3.down), out var hit, .6f) &&
                Mathf.Abs(hit.point.y - feet.y) < .15f, "Shed floor supports the authored standing height");
        }

        static IEnumerator Run() {
            var game = UnityEngine.Object.FindFirstObjectByType<VillageGame>();
            Check(game && game.transitions && game.player && game.player.origin, "Village services and original XR rig exist");
            Check(VillageStorage.overridePath == SessionState.GetString(StateKey + "SAVE", ""), "Isolated save installed before gameplay");
            var player = game.player;
            int rigID = player.xrRig.GetInstanceID();
            var gravityProviders = player.xrRig.GetComponentsInChildren<GravityProvider>(true);
            Check(gravityProviders.Length > 0, "Original rig contains the independent GravityProvider regression fixture");
            game.NewGame();
            foreach (var step in Transition(game)) yield return step;
            game.state.elder = true; game.ui.Close();
            for (int mode = 0; mode < 2; mode++) {
                bool vr = mode == 1;
                ConfigureMode(player, vr);
                player.Teleport(game.villageSpawn.position, game.villageSpawn.eulerAngles.y);
                report.AppendLine("MODE: " + (vr ? "simulated XR with the actual GravityProvider" : "desktop"));
                for (int cycle = 0; cycle < 2; cycle++) {
                    game.Enter(2);
                    foreach (var step in Transition(game)) yield return step;
                    Check(game.house == 2 && game.transitions.Current && SceneManager.sceneCount == 2, "Carpenter additive scene entered / cycle " + cycle);
                    var run = game.transitions.Current.GetComponent<ActiveWorkshopHouse>().run;
                    game.ui.Close();
                    Vector3 roomFeet = Feet(player);
                    run.BeginPractice();
                    Check(run.Running && player.ActivityLocksMovement, "Practice starts and reserves player movement");
                    Vector3 shedFeet = (vr ? run.vrPoint : run.desktopPoint).position;
                    Vector3 arenaPosition = run.transform.position;
                    Check(Vector3.Distance(Feet(player), shedFeet) < .05f, "Player arrives at the correct shed feet position");
                    foreach (var step in Wait(3.2f)) yield return step;
                    Check(Vector3.Distance(Feet(player), shedFeet) < .08f, "Player stays in the shed for over three seconds instead of falling onto the room roof");
                    Check(run.Running && player.ActivityLocksMovement, "Practice remains active with movement reserved");
                    if (vr) Check(gravityProviders.All(g => !g.enabled), "Independent XR gravity is suspended throughout the activity");
                    FloorSupports(run, shedFeet);
                    run.PauseMenu();
                    double elapsed = run.Elapsed;
                    foreach (var step in Wait(.25f)) yield return step;
                    Check(Math.Abs(run.Elapsed - elapsed) < .001 && Vector3.Distance(Feet(player), shedFeet) < .08f, "Pause freezes the round and preserves shed position");
                    run.Recalibrate();
                    Check(!game.ui.IsOpen && Vector3.Distance(Feet(player), shedFeet) < .08f, "Recenter resumes without moving the player out of the shed");
                    run.BeginPractice();
                    Check(Vector3.Distance(run.transform.position, arenaPosition) < .001f && Vector3.Distance(Feet(player), shedFeet) < .05f,
                        "Restart reuses the same shed without adding another height offset");
                    run.Stop(); game.ui.Close();
                    yield return null;
                    Check(!run.Running && !player.ActivityLocksMovement && !player.ActivityUsesPointer, "Stop releases activity movement and pointer locks");
                    Check(Vector3.Distance(Feet(player), roomFeet) < .2f, "Stop restores the original room feet position");
                    if (vr) Check(gravityProviders.All(g => g.enabled), "Independent XR gravity resumes after returning to the room");
                    run.EnterShed(false);
                    foreach (var step in Wait(.55f)) yield return step;
                    Check(run.Running && player.ActivityLocksMovement, "Fade transition can enter the shed again");
                    game.Exit();
                    foreach (var step in Transition(game)) yield return step;
                    Check(game.house == -1 && !game.transitions.Current && SceneManager.sceneCount == 1, "Direct exit during a round unloads only the Carpenter scene");
                    Check(!player.ActivityLocksMovement && !player.ActivityUsesPointer && !game.ui.IsOpen, "Direct exit restores village controls");
                    if (vr) Check(gravityProviders.All(g => g.enabled), "Village exit restores independent XR gravity");
                    Vector3 villageReturn = game.entrances[2].position;
                    Check(Vector3.Distance(Feet(player), villageReturn) < .3f, "Village return uses the authored Carpenter doorstep");
                    foreach (var step in Wait(3.2f)) yield return step;
                    Vector3 settled = Feet(player);
                    Check(Mathf.Abs(settled.y - villageReturn.y) < .6f &&
                        Vector2.Distance(new Vector2(settled.x, settled.z), new Vector2(villageReturn.x, villageReturn.z)) < .3f,
                        "Village return remains near ground level for over three seconds");
                    Check(player.xrRig.GetInstanceID() == rigID, "Original shared XR rig survives repeated house cycles");
                }
            }
            Check(!game.state.carpenterArcadeWon && !game.state.clues[2], "Cancelled practice and rounds do not award Carpenter progress");
            Check(errors.Count == 0, "No runtime errors during Carpenter transition checks");
        }
    }
}
