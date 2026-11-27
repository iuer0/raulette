#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using SemestreFinal.Menu;
using SemestreFinal.Lighting;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace Lacetania.Roulette
{
    public sealed class MenuIntroProbe : MonoBehaviour
    {
        public bool TestSkip;
        private Keyboard keyboard;
        private bool measureOnly;
        private readonly System.Collections.Generic.List<float> frameTimes = new();
        private float worstFrame, worstAt, started;
        private void Update()
        {
            if (!measureOnly || Time.unscaledTime - started < .7f) return;
            float frame = Time.unscaledDeltaTime * 1000;
            frameTimes.Add(frame);
            if (frame > worstFrame) { worstFrame = frame; worstAt = Time.unscaledTime - started; }
        }
        private void Awake()
        {
            Application.runInBackground = true;
            measureOnly = SessionState.GetBool("MenuIntroPerformance", false);
            SessionState.SetBool("MenuIntroPerformance", false);
            started = Time.unscaledTime;
            Application.logMessageReceived += OnLog;
            DontDestroyOnLoad(gameObject);
        }
        private void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        }
        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            { Debug.Log("[IntroQA] FAILED " + message + "\n" + stack); EditorApplication.Exit(1); }
        }
        private static void Check(bool value, string message)
        { if (!value) throw new Exception(message); }

        private IEnumerator Start()
        {
            yield return null;
            var bridge = FindFirstObjectByType<MenuConnection>();
            if (measureOnly)
            {
                while (bridge.IntroRunning) yield return null;
                frameTimes.Sort();
                Debug.Log($"[IntroPerf] frames={frameTimes.Count} median={frameTimes[frameTimes.Count / 2]:F2}ms p95={frameTimes[(int)((frameTimes.Count - 1) * .95f)]:F2}ms max={worstFrame:F2}ms at={worstAt:F2}s");
                EditorApplication.Exit(0);
                yield break;
            }
            var controller = FindFirstObjectByType<MenuController>();
            var rig = FindFirstObjectByType<MenuCameraRig>();
            Check(bridge.IntroRunning && controller.InputBlocked && rig.IsInIntroduction, "Startup intro did not lock the menu");
            Check(bridge.StartupIntro.BlackOpacity > .95f, "Startup did not begin in black");
            var play = FindObjectsByType<MenuOption>(FindObjectsSortMode.None).First(o => o.OptionKind == MenuOption.Kind.Play);
            controller.Confirm(play);
            Check(!bridge.Selection.Visible, "A click opened selection during intro");
            CaptureUI("Intro_00_Negro.png");
            yield return new WaitForSecondsRealtime(1.35f);
            Check(Vector3.Distance(rig.transform.position, rig.HomePose.position) > .3f, "Camera already arrived instead of travelling");
            CaptureUI("Intro_01_Encendido.png");
            if (TestSkip)
            {
                keyboard = InputSystem.AddDevice<Keyboard>("Intro_QA");
                Hold(true);
                yield return new WaitForSecondsRealtime(.35f);
                Check(bridge.StartupIntro.SkipProgress > .1f && bridge.IntroRunning, "A short hold skipped immediately");
                Hold(false);
                yield return null;
                Check(bridge.StartupIntro.SkipProgress < .02f && bridge.IntroRunning, "Releasing Space did not reset the skip bar");
                Hold(true);
                yield return new WaitForSecondsRealtime(.55f);
                CaptureUI("Intro_02_Barra_Saltar.png");
                float deadline = Time.unscaledTime + 3f;
                while (bridge.IntroRunning && Time.unscaledTime < deadline) yield return null;
                Hold(false);
                Check(!bridge.IntroRunning, "Holding Space did not finish the intro");
                InputSystem.RemoveDevice(keyboard);
                keyboard = null;
                Debug.Log("[IntroQA] PASS hold-to-skip, release resets progress, smooth handoff");
            }
            else
            {
                yield return new WaitForSecondsRealtime(1.4f);
                CaptureUI("Intro_02_Tablon.png");
                float deadline = Time.unscaledTime + 9f;
                while (bridge.IntroRunning && Time.unscaledTime < deadline) yield return null;
                Check(!bridge.IntroRunning, "Natural intro never ended");
                Debug.Log("[IntroQA] PASS natural startup cinematic");
            }
            Check(!controller.InputBlocked && !rig.IsInIntroduction &&
                Vector3.Distance(rig.transform.position, rig.HomePose.position) < .001f &&
                Quaternion.Angle(rig.transform.rotation, rig.HomePose.rotation) < .01f &&
                bridge.StartupIntro.MusicGain == 1, "Intro did not restore camera, music and input");
            foreach (var lamp in FindObjectsByType<FluorescentFlicker>(FindObjectsSortMode.None))
                Check((float)typeof(FluorescentFlicker).GetField("introductionLevel", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(lamp) < 0,
                    "A lamp remained controlled by the intro");
            CaptureUI("Intro_03_Menu.png");
            yield return new WaitForSecondsRealtime(.3f);
            controller.Confirm(play);
            Check(bridge.Selection.Visible, "Menu did not accept input after intro");
            bridge.Selection.Back();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            bridge = FindFirstObjectByType<MenuConnection>();
            controller = FindFirstObjectByType<MenuController>();
            Check(!bridge.IntroRunning && !controller.InputBlocked, "Intro replayed on returning to the menu");
            Debug.Log("[IntroQA] PASS normal menu interaction and no replay on menu return");
            EditorApplication.Exit(0);
        }
        private void Hold(bool down)
        {
            InputSystem.QueueStateEvent(keyboard, down ? new KeyboardState(Key.Space) : new KeyboardState());
            InputSystem.Update();
        }
        private static void CaptureUI(string name)
        {
            if (Application.isBatchMode) return;
            string folder = Path.GetFullPath("../CapturasQA/IntroInicio");
            Directory.CreateDirectory(folder);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name));
        }
    }
}
#endif
