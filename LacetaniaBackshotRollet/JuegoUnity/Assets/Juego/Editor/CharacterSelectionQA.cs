using Lacetania.Roulette;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lacetania.Editor
{
    [InitializeOnLoad]
    public static class CharacterSelectionQA
    {
        static CharacterSelectionQA()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("CharacterSelectionQA", false)) return;
                SessionState.SetBool("CharacterSelectionQA", false);
                new GameObject("Character_Selection_Probe").AddComponent<CharacterSelectionProbe>();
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
            SessionState.SetBool("CharacterSelectionQA", true);
            EditorApplication.isPlaying = true;
        }
    }
}
