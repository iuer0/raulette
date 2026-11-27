using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lacetania.Roulette;

namespace Lacetania.Editor
{
    [InitializeOnLoad]
    public static class RaulPlayModeQA
    {
        static RaulPlayModeQA()
        {
            EditorApplication.playModeStateChanged += state => {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("RaulPlayQA",false))
                {
                    SessionState.SetBool("RaulPlayQA",false);
                    new GameObject("Raul_PlayMode_Probe").AddComponent<RaulPlayModeProbe>();
                }
            };
        }
        public static void Run()
        {
            BuildPlayableProject.Build();
            RunSaved();
        }

        public static void RunSaved()
        {
            ValidatePlayableProject.Validate();
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            SessionState.SetBool("RaulPlayQA",true);
            EditorApplication.isPlaying = true;
        }
    }
}
