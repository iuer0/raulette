using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lacetania.Roulette;

namespace Lacetania.Editor
{
    [InitializeOnLoad]
    public static class CinematicReview
    {
        static CinematicReview()
        {
            EditorApplication.playModeStateChanged += mode => {
                if (mode == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("CinematicReview", false))
                {
                    SessionState.SetBool("CinematicReview", false);
                    new GameObject("Cinematic_Review").AddComponent<CinematicReviewProbe>();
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
            SessionState.SetBool("CinematicReview", true);
            EditorApplication.isPlaying = true;
        }
        public static void Audit()
        {
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            var view = UnityEngine.Object.FindFirstObjectByType<TableView>();
            foreach(var actor in new[]{view.guille,view.raul})
            {
                actor.gameObject.SetActive(true);
                actor.Sample(1);
                var skin=actor.model.GetComponentInChildren<SkinnedMeshRenderer>();
                var mesh=new Mesh();
                skin.BakeMesh(mesh);
                var world=new Bounds(skin.transform.TransformPoint(mesh.vertices[0]),Vector3.zero);
                foreach(var vertex in mesh.vertices) world.Encapsulate(skin.transform.TransformPoint(vertex));
                Debug.Log("[ContactAudit] "+actor.name+" head="+actor.head.position.ToString("F4")+" forward="+actor.model.forward+
                    " skin="+skin.bounds+" bakedLocal="+mesh.bounds+" bakedWorld="+world+" scale="+skin.transform.lossyScale);
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }
    }
}
