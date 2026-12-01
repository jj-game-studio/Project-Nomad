using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Nomad.Combat;
using Nomad.Monsters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Nomad.Game.Editor
{
    public static class UiArtworkVerification
    {
        private const string Key = "Nomad.UiArtworkVerification";
        private static GameManager manager;
        private static object selector, transition;
        private static int stage;
        private static double since, deadline;
        private static string failure;
        private static Mouse mouse;
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        public static void Run()
        {
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene("Assets/Nomad/Game/Game.unity");
            EditorApplication.EnterPlaymode(); Attach();
        }

        [InitializeOnLoadMethod]
        private static void Attach()
        {
            if (!SessionState.GetBool(Key, false)) return;
            deadline = EditorApplication.timeSinceStartup + 180;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
        }

        private static void Log(string text, string trace, LogType type)
        {
            if (type == LogType.Exception && trace.Contains("UnityEditor.Search.SearchDatabase") && !trace.Contains("Nomad.")) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) failure = text;
        }

        private static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method).Invoke(target, args);

        private static void Tick()
        {
            try
            {
                if (failure != null) throw new Exception(failure);
                if (EditorApplication.timeSinceStartup > deadline) throw new Exception("UI 캡처 시간 초과 stage=" + stage);
                if (!Application.isPlaying) return;
                manager ??= GameManager.Instance;
                if (manager == null || manager.IsLoading || manager.Player == null || !manager.Player.activeInHierarchy) return;
                if (EditorApplication.timeSinceStartup < since + 0.2) return;

                if (stage == 0)
                {
                    manager.OpenFieldSelect("Field");
                    selector = typeof(GameManager).GetField("fieldSelectView", Private).GetValue(manager);
                    Call(selector, "Show", FieldPreset.All.Take(4).ToArray(), new Action<FieldPreset>(_ => {}));
                }
                else if (stage == 1) Capture("field-select-4", 1920, 1080);
                else if (stage == 2) { Call(selector, "Select", 2); Capture("field-select-wide", 2560, 1080); }
                else if (stage == 3) { Call(selector, "Show", FieldPreset.All.Take(3).ToArray(), new Action<FieldPreset>(_ => {})); Capture("field-select-3", 1280, 720); }
                else if (stage == 4)
                {
                    typeof(GameManager).GetMethod("CancelFieldSelect", Private).Invoke(manager, null);
                    Type type = typeof(GameManager).Assembly.GetType("Nomad.Game.RegionTransitionView");
                    transition = Activator.CreateInstance(type, new object[] { manager.transform });
                    Call(transition, "Show"); Call(transition, "ShowDestination", "Field", "버려진 외곽");
                    ((CanvasGroup)manager.transform.GetComponentsInChildren<CanvasGroup>().First(g => g.name == "RegionTransition")).alpha = 1;
                    Call(transition, "SetProgress", 0.72f, "지형과 이동 경로를 준비하는 중");
                }
                else if (stage == 5) Capture("loading", 1920, 1080);
                else if (stage == 6) { Capture("loading-4x3", 1280, 960); Call(transition, "Hide"); }
                else if (stage == 7)
                {
                    manager.Player.GetComponent<Health>().IsInvulnerable = true;
                    typeof(GameManager).GetMethod("ChooseField", Private).Invoke(manager, new object[] { FieldPreset.All[0] });
                    stage++; since = EditorApplication.timeSinceStartup; return;
                }
                else if (stage == 8)
                {
                    PrepareHealthBars();
                    string file = Path.GetFullPath("Artifacts/ui-field-health.png");
                    ScreenCapture.CaptureScreenshot(file);
                }
                else if (stage == 9)
                {
                    if (!File.Exists(Path.GetFullPath("Artifacts/ui-field-health.png")))
                    {
                        if (EditorApplication.timeSinceStartup > since + 10) throw new Exception("게임 화면 캡처가 생성되지 않음");
                        return;
                    }
                    Debug.Log("UI_ARTWORK_PASS loading=2 fieldSelect=3 health=1 build=not-run"); Finish(0); return;
                }
                stage++; Debug.Log("UI_ART_STAGE " + stage); since = EditorApplication.timeSinceStartup;
            }
            catch (Exception error) { Debug.LogException(error); Finish(1); }
        }

        private static void PrepareHealthBars()
        {
            var actors = Object.FindObjectsByType<MonsterIdentity>(FindObjectsSortMode.None).Where(m => m.Rank != MonsterRank.Boss).Take(3).ToArray();
            if (actors.Length != 3) throw new Exception("필드 몬스터 3종 캡처 실패");
            foreach (var other in Object.FindObjectsByType<MonsterIdentity>(FindObjectsSortMode.None)) if (!actors.Contains(other)) other.gameObject.SetActive(false);
            Vector3 center = manager.Player.transform.position + Vector3.forward * 4;
            for (int i = 0; i < actors.Length; i++)
            {
                foreach (var behavior in actors[i].GetComponents<MonoBehaviour>())
                    if (behavior is not Health && behavior is not MonsterIdentity && behavior is not SegmentedHealthBar) behavior.enabled = false;
                var agent = actors[i].GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null) agent.enabled = false;
                Vector3 requested = center + Vector3.right * (i - 1) * 4;
                actors[i].transform.position = UnityEngine.AI.NavMesh.SamplePosition(requested, out var hit, 6, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : requested;
                actors[i].GetComponent<SegmentedHealthBar>().enabled = true;
                actors[i].Configure(i == 1 ? MonsterRank.Elite : MonsterRank.Normal);
                foreach (var renderer in actors[i].GetComponentsInChildren<Renderer>()) { renderer.enabled = true; renderer.forceRenderingOff = false; }
                actors[i].GetComponent<Health>().TryApplyDamage(actors[i].GetComponent<Health>().MaxHealth / 3, DamageKind.Fall);
            }
            Camera camera = Camera.main;
            foreach (var behavior in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (behavior.GetType().Name.Contains("Camera")) behavior.enabled = false;
            foreach (var behavior in camera.GetComponents<MonoBehaviour>()) behavior.enabled = false;
            camera.orthographic = true; camera.orthographicSize = 9;
            camera.transform.position = center + new Vector3(7, 10, -13); camera.transform.LookAt(center + Vector3.up);
            mouse = InputSystem.AddDevice<Mouse>(); mouse.MakeCurrent(); Physics.SyncTransforms();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = camera.WorldToScreenPoint(actors[2].transform.position + Vector3.up) });
        }

        private static void Capture(string name, int width, int height)
        {
            Camera camera = Camera.main;
            var overlays = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isActiveAndEnabled && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            var saved = overlays.Select(c => (c, c.worldCamera, c.planeDistance)).ToArray();
            var target = new RenderTexture(width, height, 24); var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture old = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                foreach (var canvas in overlays) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1; }
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0); pixels.Apply();
                Directory.CreateDirectory("Artifacts"); File.WriteAllBytes("Artifacts/ui-" + name + ".png", pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null; RenderTexture.active = old;
                foreach (var state in saved) { state.c.renderMode = RenderMode.ScreenSpaceOverlay; state.c.worldCamera = state.worldCamera; state.c.planeDistance = state.planeDistance; }
                Object.DestroyImmediate(pixels); target.Release(); Object.DestroyImmediate(target); Canvas.ForceUpdateCanvases();
            }
        }

        private static void Finish(int code)
        {
            SessionState.SetBool(Key, false); EditorApplication.update -= Tick; Application.logMessageReceived -= Log;
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            EditorApplication.Exit(code);
        }
    }
}
