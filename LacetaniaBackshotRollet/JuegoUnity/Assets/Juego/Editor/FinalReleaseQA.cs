using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lacetania.Roulette;
namespace Lacetania.Editor
{
    [InitializeOnLoad]
    public static class FinalReleaseQA
    {
        static FinalReleaseQA()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if(state!=PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("FinalReleaseQA",false))return;
                SessionState.SetBool("FinalReleaseQA",false);
                if(SessionState.GetBool("FinalFrameQA",false)){SessionState.SetBool("FinalFrameQA",false);new GameObject("FinalFrameQA").AddComponent<FinalFrameProbe>();}
                else new GameObject("FinalReleaseQA").AddComponent<FinalReleaseProbe>();
            };
        }
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            if(!Application.isBatchMode){var type=System.Type.GetType("UnityEditor.GameView,UnityEditor");if(type!=null)EditorWindow.GetWindow(type).Focus();}
            SessionState.SetBool("FinalReleaseQA",true);EditorApplication.isPlaying=true;
        }
        public static void RunSmoking(){SessionState.SetBool("ReleaseSmokingOnly",true);Run();}
        public static void RunPerformance()
        {
            EditorSceneManager.OpenScene("Assets/SemestreFinal/Scenes/MainMenu.unity");
            if(!Application.isBatchMode){var type=System.Type.GetType("UnityEditor.GameView,UnityEditor");if(type!=null)EditorWindow.GetWindow(type).Focus();}
            SessionState.SetBool("FinalFrameQA",true);SessionState.SetBool("FinalReleaseQA",true);EditorApplication.isPlaying=true;
        }
    }
}
