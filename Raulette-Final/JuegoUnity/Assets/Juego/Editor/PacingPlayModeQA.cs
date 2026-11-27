using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lacetania.Roulette;

namespace Lacetania.Editor
{
    [InitializeOnLoad]
    public static class PacingPlayModeQA
    {
        static PacingPlayModeQA()
        {
            EditorApplication.playModeStateChanged += state => {
                if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("PacingQA",false))
                {
                    SessionState.SetBool("PacingQA",false);
                    new GameObject("Pacing_PlayMode_Probe").AddComponent<PacingPlayModeProbe>();
                }
                if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("ChoicePreview",false))
                {
                    SessionState.SetBool("ChoicePreview",false);
                    new GameObject("Choice_Preview_Probe").AddComponent<ChoicePreviewProbe>();
                }
            };
        }
        public static void Preview()
        {
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            var type=System.Type.GetType("UnityEditor.GameView,UnityEditor");
            if(type!=null)EditorWindow.GetWindow(type).Focus();
            SessionState.SetBool("ChoicePreview",true);
            EditorApplication.isPlaying=true;
        }
        public static void Run()
        {
            ValidatePlayableProject.Validate();
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            SessionState.SetBool("PacingQA",true);
            EditorApplication.isPlaying=true;
        }
    }
}
