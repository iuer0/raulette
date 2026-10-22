// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SemestreFinal.Editor
{
    /// <summary>
    /// Exportaciones para pasar el aula al resto del equipo:
    ///  - .unitypackage con la escena y todo lo que usa (para abrirla en otro proyecto Unity URP);
    ///  - OBJ + MTL de la geometría (para usarla como escenario de referencia en Blender).
    /// Uso: Unity.exe -batchmode -projectPath ... -executeMethod SemestreFinal.Editor.InstitutoExport.ExportAula -exportDir <carpeta> -quit
    /// </summary>
    public static class InstitutoExport
    {
        private const string AulaScene = "Assets/SemestreFinal/Scenes/AulaProfesores.unity";

        [MenuItem("Semestre Final/Exportar Aula (paquete + OBJ)")]
        public static void ExportAulaMenu()
        {
            string dir = EditorUtility.SaveFolderPanel("Carpeta de exportación", "", "Aula_Exportada");
            if (!string.IsNullOrEmpty(dir)) Export(dir);
        }

        public static void ExportAula()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-exportDir");
            Export(i >= 0 && i + 1 < args.Length ? args[i + 1] : Path.GetFullPath("Exports"));
        }

        private static void Export(string dir)
        {
            Directory.CreateDirectory(dir);
            AssetDatabase.ExportPackage(AulaScene, Path.Combine(dir, "AulaProfesores.unitypackage"),
                ExportPackageOptions.IncludeDependencies);
            Debug.Log("[Instituto] Paquete: " + Path.Combine(dir, "AulaProfesores.unitypackage"));

            EditorSceneManager.OpenScene(AulaScene);
            ExportObj(Path.Combine(dir, "Aula_Blender"), "AulaProfesores");
        }

        /// <summary>
        /// Para animar en Blender viendo lo mismo que el jugador: OBJ del aula, Raúl tal como está en Unity (malla aparte,
        /// de referencia) y un JSON con la cámara del jugador sentado y el punto donde se sienta Raúl.
        /// Todo en coordenadas OBJ (X invertida). Lo monta en un .blend el script de Blender de la entrega.
        /// Uso: ... -executeMethod SemestreFinal.Editor.InstitutoExport.ExportPlayerView -exportDir <carpeta> -quit
        /// </summary>
        public static void ExportPlayerView()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-exportDir");
            string dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : Path.GetFullPath("Exports/VistaJugador");
            Directory.CreateDirectory(dir);

            EditorSceneManager.OpenScene(AulaScene);
            // El cuerpo del jugador 1 taparía la cámara (en Play lo oculta la intro). La escena no se guarda.
            GameObject.Find("Jugador1_Placeholder")?.SetActive(false);
            ExportObj(dir, "AulaProfesores");

            var raul = Object.FindAnyObjectByType<SemestreFinal.Gameplay.TeacherSequence>();
            var skinned = raul != null ? raul.GetComponentsInChildren<SkinnedMeshRenderer>() : new SkinnedMeshRenderer[0];
            ExportObj(dir, "Raul_Referencia_Unity", skinned);

            var seated = GameObject.Find("Recorrido/7_Sentado")?.transform;
            var camera = GameObject.Find("Camara_Jugador1_Intro")?.GetComponent<Camera>();
            var look = camera != null ? camera.GetComponent<SemestreFinal.Gameplay.SeatedLook>() : null;
            if (seated == null || camera == null || raul == null)
            {
                Debug.LogError("[Instituto] Falta la pose sentado, la cámara o Raúl en la escena.");
                return;
            }

            var ci = CultureInfo.InvariantCulture;
            string V(Vector3 v) => string.Format(ci, "[{0:0.#####}, {1:0.#####}, {2:0.#####}]", -v.x, v.y, v.z);
            float F(string field) => look != null ? new SerializedObject(look).FindProperty(field).floatValue : 0f;
            var json = new StringBuilder("{\n");
            json.Append("  \"nota\": \"Coordenadas OBJ (Unity con X invertida, Y arriba). Medidas en metros.\",\n");
            json.Append($"  \"camara_posicion\": {V(seated.position)},\n");
            json.Append($"  \"camara_adelante\": {V(seated.forward)},\n");
            json.Append($"  \"camara_arriba\": {V(seated.up)},\n");
            json.Append(string.Format(ci, "  \"fov_vertical\": {0:0.##},\n", camera.fieldOfView));
            json.Append("  \"resolucion\": [1280, 720],\n");
            json.Append(string.Format(ci, "  \"mirar_max_lados\": {0:0.#},\n  \"mirar_max_abajo\": {1:0.#},\n  \"mirar_max_arriba\": {2:0.#},\n",
                F("maxYaw"), F("maxPitchDown"), F("maxPitchUp")));
            json.Append($"  \"raul_posicion\": {V(raul.transform.position)},\n");
            json.Append($"  \"raul_adelante\": {V(raul.transform.forward)}\n");
            json.Append("}\n");
            File.WriteAllText(Path.Combine(dir, "camara_jugador.json"), json.ToString());
            Debug.Log("[Instituto] Vista del jugador exportada en " + dir + "\n" + json);
        }

        /// <summary>
        /// Geometría visible en coordenadas de mundo. Unity es de mano izquierda y OBJ de mano derecha:
        /// se invierte X y el orden de los vértices de cada triángulo. Sin textos ni partículas.
        /// </summary>
        private static void ExportObj(string dir, string name, SkinnedMeshRenderer[] skinned = null)
        {
            Directory.CreateDirectory(dir);
            var ci = CultureInfo.InvariantCulture;
            var obj = new StringBuilder($"# Semestre Final - {name} (exportado desde Unity)\nmtllib {name}.mtl\n");
            var mtl = new StringBuilder();
            var materials = new Dictionary<Material, string>();
            int offset = 1, objects = 0;

            // Sin lista de skinned: la geometría fija de la escena. Con lista: esas mallas en su pose actual.
            var items = new List<(string name, Mesh mesh, Matrix4x4 m, Renderer renderer)>();
            if (skinned == null)
            {
                foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.InstanceID))
                {
                    var r = filter.GetComponent<MeshRenderer>();
                    if (r == null || !r.enabled || filter.sharedMesh == null || !filter.gameObject.activeInHierarchy) continue;
                    if (filter.GetComponent<TMP_Text>() != null) continue;
                    items.Add((filter.name, filter.sharedMesh, filter.transform.localToWorldMatrix, r));
                }
            }
            else
            {
                foreach (var r in skinned)
                {
                    var baked = new Mesh();
                    r.BakeMesh(baked, true); // Vértices ya escalados, en el espacio del transform del renderer.
                    items.Add((r.name, baked, Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one), r));
                }
            }

            foreach (var item in items)
            {
                var renderer = item.renderer;
                var mesh = item.mesh;
                var m = item.m;
                obj.Append($"o {Clean(item.name)}_{objects++}\n");
                var vertices = mesh.vertices;
                var normals = mesh.normals;
                var uvs = mesh.uv;
                foreach (var v in vertices)
                {
                    var w = m.MultiplyPoint3x4(v);
                    obj.Append(string.Format(ci, "v {0:0.#####} {1:0.#####} {2:0.#####}\n", -w.x, w.y, w.z));
                }
                foreach (var uv in uvs) obj.Append(string.Format(ci, "vt {0:0.#####} {1:0.#####}\n", uv.x, uv.y));
                foreach (var n in normals)
                {
                    var w = m.MultiplyVector(n).normalized;
                    obj.Append(string.Format(ci, "vn {0:0.####} {1:0.####} {2:0.####}\n", -w.x, w.y, w.z));
                }

                var shared = renderer.sharedMaterials;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var mat = s < shared.Length ? shared[s] : null;
                    if (mat != null)
                    {
                        if (!materials.TryGetValue(mat, out var mname))
                        {
                            mname = Clean(mat.name);
                            materials[mat] = mname;
                            WriteMaterial(mtl, mat, mname, dir, ci);
                        }
                        obj.Append($"usemtl {mname}\n");
                    }
                    var tris = mesh.GetTriangles(s);
                    bool hasUv = uvs.Length == vertices.Length, hasN = normals.Length == vertices.Length;
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        obj.Append('f');
                        foreach (int k in new[] { tris[t], tris[t + 2], tris[t + 1] }) // Orden invertido por el espejo en X.
                        {
                            int idx = k + offset;
                            obj.Append(hasUv && hasN ? $" {idx}/{idx}/{idx}" : hasN ? $" {idx}//{idx}" : $" {idx}");
                        }
                        obj.Append('\n');
                    }
                }
                offset += vertices.Length;
            }

            File.WriteAllText(Path.Combine(dir, name + ".obj"), obj.ToString());
            File.WriteAllText(Path.Combine(dir, name + ".mtl"), mtl.ToString());
            Debug.Log($"[Instituto] OBJ: {Path.Combine(dir, name + ".obj")} ({objects} objetos, {materials.Count} materiales)");
        }

        private static void WriteMaterial(StringBuilder mtl, Material mat, string name, string dir, CultureInfo ci)
        {
            var color = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
            mtl.Append($"newmtl {name}\n");
            mtl.Append(string.Format(ci, "Kd {0:0.###} {1:0.###} {2:0.###}\n", color.r, color.g, color.b));
            if (color.a < 0.99f) mtl.Append(string.Format(ci, "d {0:0.###}\n", color.a));
            var tex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
            string path = tex != null ? AssetDatabase.GetAssetPath(tex) : null;
            // Las texturas de detalle (grises, Art/Textures) solo modulan el color en URP; el importador OBJ de Blender
            // las pondría EN LUGAR del color. Se exportan solo las texturas con imagen propia (p. ej. la cara de Raúl).
            bool detailTexture = path != null && path.Replace('\\', '/').Contains("/Art/Textures/");
            if (!detailTexture && !string.IsNullOrEmpty(path) && File.Exists(path))
            {
                string file = Path.GetFileName(path);
                File.Copy(path, Path.Combine(dir, file), true);
                var scale = mat.GetTextureScale("_BaseMap");
                mtl.Append(string.Format(ci, "map_Kd -s {0:0.###} {1:0.###} 1 {2}\n", scale.x, scale.y, file));
            }
            mtl.Append('\n');
        }

        private static string Clean(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_');
            return sb.ToString();
        }
    }
}
