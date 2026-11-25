using System.Collections.Generic;
using System.IO;
using Lacetania.Roulette;
using UnityEditor;
using UnityEngine;

namespace Lacetania.Editor
{
    internal static class TeacherDeskLook
    {
        private const string Materials = "Assets/Juego/Materials/";
        private const string Characters = "Assets/Juego/Models/Personajes/";

        public static void MatteCharacterMaterial(Material material)
        {
            bool cloth = material.name.StartsWith("Ropa") || material.name.Contains("Camiseta") ||
                         material.name.Contains("Chandal");
            material.SetFloat("_Smoothness", cloth ? .04f : .10f);
            material.SetFloat("_Metallic", 0f);
            // Texture and base color keep defining the skin and hair, including first-person arms.
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(material);
        }

        public static void Apply(TableView view)
        {
            GuilleFaceNormals.Apply(view.guille.transform);
            foreach (var character in new[] { "Raul", "Guille" })
                foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { Characters + character }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileNameWithoutExtension(path).StartsWith(character + "_"))
                        MatteCharacterMaterial(AssetDatabase.LoadAssetAtPath<Material>(path));
                }

            var housing = MaterialFor("VidasAcero1129", new Color(.13f, .15f, .15f), .33f, .36f);
            var socket = MaterialFor("VidasAnillo1129", new Color(.22f, .23f, .22f), .46f, .37f);
            var glass = MaterialFor("VidasVidrioApagado1129", new Color(.12f, .13f, .12f), 0f, .34f);
            var blue = MaterialFor("VidasVidrioAzul1129", new Color(.10f, .39f, .47f), 0f, .34f,
                new Color(.04f, .53f, .77f));
            var amber = MaterialFor("VidasVidrioAmbar1129", new Color(.51f, .27f, .09f), 0f, .34f,
                new Color(.77f, .31f, .055f));
            var fracture = MaterialFor("VidasVidrioFisura1129", new Color(.045f, .048f, .045f), 0f, .02f);
            var fractureEdge = MaterialFor("VidasVidrioBorde1129", new Color(.44f, .46f, .42f), 0f, .25f);
            var crackMesh = CrackMesh();
            for (int p = 0; p < view.lifeBars.Length; p++)
            {
                var bar = view.lifeBars[p];
                bar.Find("Soporte_vidas").GetComponent<Renderer>().sharedMaterial = housing;
                foreach (Transform child in bar)
                    if (child.name == "Casilla_vida")
                    {
                        child.localScale = new Vector3(.034f, .004f, .034f);
                        child.GetComponent<Renderer>().sharedMaterial = socket;
                    }
            }
            for (int i = 0; i < view.lifeTokens.Length; i++)
            {
                var token = view.lifeTokens[i];
                token.gameObject.SetActive(true);
                var pilot = token.GetComponent<LifePilot>() ?? token.gameObject.AddComponent<LifePilot>();
                pilot.lens = token.GetComponent<Renderer>();
                pilot.unlit = glass;
                pilot.lit = i < 6 ? blue : amber;
                var crack = token.Find("Cristal_Agrietado");
                if (crack == null)
                {
                    crack = new GameObject("Cristal_Agrietado", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                    crack.SetParent(token, false);
                }
                crack.localRotation = Quaternion.Euler(0, i * 71f, 0);
                crack.GetComponent<MeshFilter>().sharedMesh = crackMesh;
                var renderer = crack.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = new[] { fracture, fractureEdge };
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pilot.brokenGlass = crack.gameObject;
                pilot.ResetPilot();
            }
        }

        private static Material MaterialFor(string name, Color color, float metallic, float smoothness, Color emission = default)
        {
            string path = Materials + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (emission != default)
            {
                material.SetColor("_EmissionColor", emission);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh CrackMesh()
        {
            const string path = Materials + "VidasVidrioFisura1129.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved != null) return saved;
            var impact = new Vector2(-.10f, .05f);
            var elbow = new Vector2(.12f, .20f);
            var stem = new Vector2(-.06f, -.12f);
            var segments = new[] {
                (impact, elbow), (elbow, new Vector2(.28f,.34f)), (elbow, new Vector2(.38f,.06f)),
                (impact, new Vector2(-.42f,.23f)), (impact, stem), (stem, new Vector2(-.23f,-.36f)),
                (stem, new Vector2(.15f,-.41f)), (stem, new Vector2(.17f,-.15f))
            };
            var vertices = new List<Vector3>();
            var dark = new List<int>();
            var edge = new List<int>();
            foreach (var (a, b) in segments)
                for (int i = 0; i < 4; i++)
                {
                    var from = Vector2.Lerp(a, b, i / 4f);
                    var to = Vector2.Lerp(a, b, (i + 1) / 4f);
                    var along = (to - from).normalized;
                    var side = new Vector2(-along.y, along.x);
                    Strip(from, to, side, -.037f, .018f, vertices, dark);
                    Strip(from, to, side, .018f, .048f, vertices, edge);
                }
            var mesh = new Mesh { name = "Fisuras de lente", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(dark, 0);
            mesh.SetTriangles(edge, 1);
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void Strip(Vector2 from, Vector2 to, Vector2 side, float near, float far,
            List<Vector3> vertices, List<int> triangles)
        {
            int n = vertices.Count;
            foreach (var point in new[] { from + side * near, from + side * far, to + side * near, to + side * far })
                vertices.Add(new Vector3(point.x, Mathf.Sqrt(Mathf.Max(0, .25f - point.sqrMagnitude)) + .035f, point.y));
            triangles.AddRange(new[] { n, n + 1, n + 2, n + 2, n + 1, n + 3 });
        }
    }
}
