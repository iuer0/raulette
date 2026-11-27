using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Lacetania.Editor
{
    internal static class GuilleFaceNormals
    {
        public static void Apply(Transform character, string modelName = "Guille", string[] headMaterials = null)
        {
            string folder = "Assets/Juego/Models/Personajes/" + modelName + "/";
            string path = folder + modelName + "_CabezaSuave.asset";
            var original = AssetDatabase.LoadAssetAtPath<GameObject>(folder + modelName + "_Final.fbx");
            var source = original.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
            foreach (var skin in character.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                // First-person arms are a cropped mesh and must stay cropped.
                if (skin.sharedMesh != source && AssetDatabase.GetAssetPath(skin.sharedMesh) != path) continue;
                var mesh = UnityEngine.Object.Instantiate(source);
                mesh.name = modelName + " · sombreado continuo de cabeza";
                SmoothHead(mesh, skin.sharedMaterials, headMaterials);
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing == null) AssetDatabase.CreateAsset(mesh, path);
                else
                {
                    EditorUtility.CopySerialized(mesh, existing);
                    UnityEngine.Object.DestroyImmediate(mesh);
                    mesh = existing;
                    EditorUtility.SetDirty(mesh);
                }
                skin.sharedMesh = mesh;
                EditorUtility.SetDirty(skin);
            }
        }

        private static void SmoothHead(Mesh mesh, Material[] materials, string[] headMaterials)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var contributions = new Vector3[vertices.Length];
            var selected = new bool[vertices.Length];
            for (int part = 0; part < mesh.subMeshCount; part++)
            {
                string name = materials[part].name;
                if (headMaterials != null)
                {
                    if (Array.IndexOf(headMaterials, name) < 0) continue;
                }
                else if (name != "Cabeza Seca" && name != "Material.001" &&
                    name != "Material.002" && name != "Nuca_NuevoColor") continue;
                var triangles = mesh.GetTriangles(part);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    var normal = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                    if (normal.sqrMagnitude < 1e-20f) continue;
                    Accumulate(a, b, c, normal.normalized);
                    Accumulate(b, c, a, normal.normalized);
                    Accumulate(c, a, b, normal.normalized);
                }
            }
            var groups = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < vertices.Length; i++)
            {
                if (!selected[i]) continue;
                var point = vertices[i] * 100000f;
                var key = new Vector3Int(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.y), Mathf.RoundToInt(point.z));
                if (!groups.TryGetValue(key, out var group)) groups[key] = group = new List<int>();
                group.Add(i);
            }
            int changed = 0;
            foreach (var group in groups.Values)
            {
                var sum = Vector3.zero;
                foreach (int index in group) sum += contributions[index];
                if (sum.sqrMagnitude < 1e-12f) continue;
                var normal = sum.normalized;
                foreach (int index in group)
                {
                    if (Vector3.Angle(normals[index], normal) > .1f) changed++;
                    normals[index] = normal;
                }
            }
            if (changed == 0) throw new InvalidOperationException("No se encontraron normales de cabeza que suavizar.");
            mesh.normals = normals;
            mesh.RecalculateTangents();
            Debug.Log("[GuilleFace] Suavizadas " + changed + " normales de cabeza/cuello; vértices, UV, pesos y triángulos conservados.");

            void Accumulate(int a, int b, int c, Vector3 face)
            {
                selected[a] = true;
                float corner = Vector3.Angle(vertices[b] - vertices[a], vertices[c] - vertices[a]) * Mathf.Deg2Rad;
                contributions[a] += face * corner;
            }
        }
    }
}
