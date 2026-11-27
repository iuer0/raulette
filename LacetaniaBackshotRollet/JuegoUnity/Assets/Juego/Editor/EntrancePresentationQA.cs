using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lacetania.Roulette;
namespace Lacetania.Editor
{
    [InitializeOnLoad]
    public static class EntrancePresentationQA
    {
        static EntrancePresentationQA()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if(state!=PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("EntrancePresentationQA",false))return;
                SessionState.SetBool("EntrancePresentationQA",false);
                new GameObject("EntrancePresentationQA").AddComponent<EntrancePresentationProbe>();
            };
        }
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/SemestreFinal/Scenes/MainMenu.unity");
            var type=System.Type.GetType("UnityEditor.GameView,UnityEditor");
            if(type!=null && !Application.isBatchMode)EditorWindow.GetWindow(type).Focus();
            SessionState.SetBool("EntrancePresentationQA",true);EditorApplication.isPlaying=true;
        }
        public static void PreviewMenu()
        {
            SessionState.SetBool("EntranceMenuPreview",true);Run();
        }
    }
}
