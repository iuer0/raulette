using System;
using System.IO;
using System.Linq;
using Lacetania.Roulette;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lacetania.Editor
{
    public static class GuilleFaceReview
    {
        public static void FixAndCapture()
        {
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            var view = UnityEngine.Object.FindFirstObjectByType<TableView>();
            GuilleFaceNormals.Apply(view.guille.transform);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Juego/Models/Personajes/Guille/Guille_Final.fbx")
                .GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
            var result = view.guille.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
            if (!source.vertices.SequenceEqual(result.vertices) ||
                !source.triangles.SequenceEqual(result.triangles) ||
                !source.uv.SequenceEqual(result.uv) ||
                !source.boneWeights.SequenceEqual(result.boneWeights) ||
                !source.bindposes.SequenceEqual(result.bindposes))
                throw new Exception("La corrección alteró la geometría o el rig");
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            EditorSceneManager.SaveScene(view.gameObject.scene);
            var prefabPath = "Assets/Juego/Models/Personajes/Guille/Guille_Final.prefab";
            var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                GuilleFaceNormals.Apply(prefab.transform);
                PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            AssetDatabase.SaveAssets();
            view.guille.Sample(1);
            Capture(view, "Guille_Despues");
            Debug.Log("[GuilleFace] PASS geometría, UV, pesos y bindposes idénticos; escena y prefab actualizados.");
        }

        public static void Audit()
        {
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            var view = UnityEngine.Object.FindFirstObjectByType<TableView>();
            var driver = view.guille;
            driver.Sample(1);
            foreach (var skin in driver.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = skin.sharedMesh;
                Debug.Log("[Face] " + skin.name + " " + AssetDatabase.GetAssetPath(mesh) + " vertices=" + mesh.vertexCount);
                var vertices = mesh.vertices;
                var normals = mesh.normals;
                var weights = mesh.boneWeights;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var indices = mesh.GetTriangles(s).Distinct().ToArray();
                    var seams = indices.GroupBy(i => vertices[i]).Where(g => g.Count() > 1).ToArray();
                    float split = seams.Length == 0 ? 0 : seams.Max(g => g.Max(i => g.Max(j => Vector3.Angle(normals[i], normals[j]))));
                    var bones = indices.Select(i => weights[i].boneIndex0).GroupBy(i => i)
                        .OrderByDescending(g => g.Count()).Take(5).Select(g => skin.bones[g.Key].name + ":" + g.Count());
                    Debug.Log("[Face] part=" + s + " mat=" + skin.sharedMaterials[s].name + " verts=" + indices.Length +
                        " seams=" + seams.Length + " maxNormalSplit=" + split + " bones=" + string.Join(",", bones));
                }
            }
            Capture(view, "Guille_Antes");
        }

        public static void Capture(TableView view, string name)
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../CapturasQA/CaraGuille"));
            Directory.CreateDirectory(folder);
            var camera = view.tableCamera;
            var head = view.guille.head.position;
            camera.transform.SetPositionAndRotation(head + new Vector3(0, -.035f, .75f),
                Quaternion.LookRotation(head + Vector3.down * .035f - (head + new Vector3(0, -.035f, .75f))));
            camera.fieldOfView = 30f;
            var rt = new RenderTexture(768, 768, 24);
            camera.targetTexture = rt;
            camera.Render(); camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var image = new Texture2D(768, 768, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 768, 768), 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            camera.targetTexture = null; RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
