using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lacetania.Roulette;

namespace Lacetania.Editor
{
    [InitializeOnLoad]
    public static class RaulArmReview
    {
        static RaulArmReview()
        {
            EditorApplication.playModeStateChanged += mode => {
                if(mode==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("ArmReview",false))
                {
                    SessionState.SetBool("ArmReview",false);
                    var probe=new GameObject("Character_Arm_Review").AddComponent<RaulArmReviewProbe>();
                    probe.reviewGuille=SessionState.GetBool("ReviewGuille",false);
                    SessionState.SetBool("ReviewGuille",false);
                }
            };
        }
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            SessionState.SetBool("ArmReview",true);
            EditorApplication.isPlaying=true;
        }
        public static void Rebuild()
        {
            BuildPlayableProject.Build();
            Run();
        }
        public static void Guille()
        {
            SessionState.SetBool("ReviewGuille",true);
            Run();
        }
    }
}
