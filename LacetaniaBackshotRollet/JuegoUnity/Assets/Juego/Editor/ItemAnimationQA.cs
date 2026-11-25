using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lacetania.Roulette;

namespace Lacetania.Editor
{
    [InitializeOnLoad]
    public static class ItemAnimationQA
    {
        static ItemAnimationQA()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("ItemAnimationQA", false)) return;
                SessionState.SetBool("ItemAnimationQA", false);
                new GameObject("Item_Animation_Probe").AddComponent<ItemAnimationProbe>();
            };
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            SessionState.SetBool("ItemAnimationQA", true);
            EditorApplication.isPlaying = true;
        }
    }
}
