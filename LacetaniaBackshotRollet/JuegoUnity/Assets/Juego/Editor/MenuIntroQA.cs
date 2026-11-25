using Lacetania.Roulette;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lacetania.Editor
{
    [InitializeOnLoad]
    public static class MenuIntroQA
    {
        static MenuIntroQA()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("MenuIntroQA", false)) return;
                SessionState.SetBool("MenuIntroQA", false);
                new GameObject("Menu_Intro_Probe").AddComponent<MenuIntroProbe>().TestSkip = SessionState.GetBool("MenuIntroSkip", false);
            };
        }
        public static void RunNatural() => Run(false);
        public static void RunSkip() => Run(true);
        public static void RunPerformance()
        {
            SessionState.SetBool("MenuIntroPerformance", true);
            Run(false);
        }
        private static void Run(bool skip)
        {
            EditorSceneManager.OpenScene("Assets/SemestreFinal/Scenes/MainMenu.unity");
            if (!Application.isBatchMode)
            {
                var type = System.Type.GetType("UnityEditor.GameView,UnityEditor");
                if (type != null) EditorWindow.GetWindow(type).Focus();
            }
            SessionState.SetBool("MenuIntroQA", true);
            SessionState.SetBool("MenuIntroSkip", skip);
            EditorApplication.isPlaying = true;
        }
    }
}
