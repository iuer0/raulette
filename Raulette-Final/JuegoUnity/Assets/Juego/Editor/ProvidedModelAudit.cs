using System;
using UnityEditor;
using UnityEngine;

namespace Lacetania.Editor
{
    public static class ProvidedModelAudit
    {
        public static void Run()
        {
            foreach (string name in new[] { "FINALLY.fbx", "T34_85_low.fbx", "Guille_Final.fbx" })
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Juego/Models" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!path.EndsWith("/" + name, StringComparison.OrdinalIgnoreCase)) continue;
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                    Debug.Log("[ModelAudit] " + name + " path=" + path);
                    foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                    {
                        var mf = renderer.GetComponent<MeshFilter>();
                        var smr = renderer as SkinnedMeshRenderer;
                        var mesh = mf != null ? mf.sharedMesh : smr != null ? smr.sharedMesh : null;
                        string mats = string.Join(",", Array.ConvertAll(renderer.sharedMaterials, m => m == null ? "null" : m.name));
                        Debug.Log("[ModelAudit] renderer=" + renderer.name + " bounds=" + renderer.bounds +
                                  " verts=" + (mesh == null ? 0 : mesh.vertexCount) + " tris=" +
                                  (mesh == null ? 0 : mesh.triangles.Length / 3) + " materials=" + mats);
                        if (name == "FINALLY.fbx" && mesh != null) AuditComponents(mesh, renderer.transform);
                    }
                    UnityEngine.Object.DestroyImmediate(instance);
                    break;
                }
            }
        }

        private static void AuditComponents(Mesh mesh, Transform visual)
        {
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            var parent = new int[vertices.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int root = Find(triangles[i]);
                parent[Find(triangles[i + 1])] = root;
                parent[Find(triangles[i + 2])] = root;
            }
            var groups = new System.Collections.Generic.Dictionary<int, (int count, Bounds bounds)>();
            for (int i = 0; i < vertices.Length; i++)
            {
                int key = Find(i);
                if (!groups.TryGetValue(key, out var entry)) entry = (0, new Bounds(visual.TransformPoint(vertices[i]), Vector3.zero));
                entry.count++;
                entry.bounds.Encapsulate(visual.TransformPoint(vertices[i]));
                groups[key] = entry;
            }
            foreach (var entry in groups)
                if (entry.Value.count > 15)
                    Debug.Log("[ModelAudit] cigar component key=" + entry.Key + " vertices=" + entry.Value.count +
                              " center=" + entry.Value.bounds.center.ToString("F4") +
                              " size=" + entry.Value.bounds.size.ToString("F4"));
            var uv = mesh.uv;
            foreach (int key in new[] { Find(420), Find(2468) })
            {
                Vector2 low = new Vector2(1, 1), high = Vector2.zero;
                for (int i = 0; i < vertices.Length; i++)
                    if (Find(i) == key)
                    {
                        low = Vector2.Min(low, uv[i]);
                        high = Vector2.Max(high, uv[i]);
                    }
                Debug.Log("[ModelAudit] cigar selected key=" + key + " UV=" + low.ToString("F4") + " to " + high.ToString("F4"));
            }
        }
    }
}
