using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lacetania.Roulette;
namespace Lacetania.Editor
{
    [InitializeOnLoad]
    public static class TargetPickingQA
    {
        static TargetPickingQA()
        {
            EditorApplication.playModeStateChanged += state => {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("TargetPickingQA",false)) return;
                SessionState.SetBool("TargetPickingQA",false);
                new GameObject("TargetPickingQA").AddComponent<TargetPickingProbe>();
            };
        }
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            SessionState.SetBool("TargetPickingQA",true);
            EditorApplication.isPlaying=true;
        }
    }
}
