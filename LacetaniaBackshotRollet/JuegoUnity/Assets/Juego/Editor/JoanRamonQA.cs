using Lacetania.Roulette;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lacetania.Editor
{
    [InitializeOnLoad]
    public static class JoanRamonQA
    {
        static JoanRamonQA()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("JoanRamonQA", false)) return;
                SessionState.SetBool("JoanRamonQA", false);
                new GameObject("JoanRamon_Probe").AddComponent<JoanRamonProbe>();
            };
        }
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/SemestreFinal/Scenes/MainMenu.unity");
            if (!Application.isBatchMode)
            {
                var type = System.Type.GetType("UnityEditor.GameView,UnityEditor");
                if (type != null) EditorWindow.GetWindow(type).Focus();
            }
            SessionState.SetBool("JoanRamonQA", true);
            EditorApplication.isPlaying = true;
        }
    }
}
