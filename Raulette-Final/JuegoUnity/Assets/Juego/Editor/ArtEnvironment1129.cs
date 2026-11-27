using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lacetania.Editor
{
    public static class ArtEnvironment1129
    {
        const string GroupName = "Patio_Servicio_Nocturno";
        const string AssetRoot = "Assets/Juego/Materials/";

        public static void Apply(Transform room)
        {
            if (room == null) return;
            DressWindowDesk(room.Find("Mobiliario"));
            var exterior = room.Find("Exterior_Noche");
            if (exterior == null) return;
            var sidewalk = exterior.Find("Acera_Lateral");
            var rearWall = exterior.Find("Muro_Fondo");
            if (sidewalk == null || rearWall == null) return;

            var previous = exterior.Find(GroupName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            var root = new GameObject(GroupName).transform;
            root.SetParent(exterior, false);

            var steel = MaterialFor("PatioAcero", new Color(.135f, .17f, .17f), new Color(.018f, .027f, .028f));
            var box = MaterialFor("PatioChapa", new Color(.21f, .25f, .24f), new Color(.025f, .033f, .031f));
            var practical = MaterialFor("PatioBaliza", new Color(.27f, .21f, .14f), new Color(.48f, .31f, .15f));
            var rearFace = rearWall.localPosition.z - rearWall.localScale.z * .5f;
            var rearTop = rearWall.localPosition.y + rearWall.localScale.y * .5f;

            // Fence profile extends the existing low wall without concealing the far building.
            var fenceCenter = rearWall.localPosition.x - 1.05f;
            for (int i = 0; i < 7; i++)
                Piece(root, $"Barrote_{i}", new Vector3(fenceCenter + (i - 3) * .36f, rearTop + .24f, rearFace),
                    new Vector3(.045f, .48f, .045f), steel);
            Piece(root, "Pasamano", new Vector3(fenceCenter, rearTop + .46f, rearFace), new Vector3(2.24f, .045f, .065f), steel);

            // Service cabinet and marker on the pavement, facing the classroom windows.
            var paving = sidewalk.localPosition;
            var foot = paving.y + sidewalk.localScale.y * .5f;
            var cabinet = new Vector3(paving.x + .78f, foot + .47f, paving.z - .94f);
            Piece(root, "Armario_Servicio", cabinet, new Vector3(.40f, .90f, .63f), box);
            Piece(root, "Tapa_Armario", cabinet + new Vector3(0, .46f, 0), new Vector3(.46f, .045f, .69f), steel);
            Piece(root, "Junta_Armario", cabinet + new Vector3(-.203f, 0, 0), new Vector3(.015f, .84f, .018f), steel);
            Piece(root, "Baliza_Armario", cabinet + new Vector3(-.215f, .30f, .18f), new Vector3(.022f, .053f, .10f), practical);
            var glow = new GameObject("Luz_Local_Patio").AddComponent<Light>();
            glow.transform.SetParent(root, false);
            glow.transform.localPosition = cabinet + new Vector3(-.25f, .30f, .18f);
            glow.type = LightType.Point;
            glow.lightmapBakeType = LightmapBakeType.Realtime;
            glow.shadows = LightShadows.None;
            glow.color = new Color(1f, .72f, .44f);
            glow.intensity = .16f;
            glow.range = .95f;

            // Low bollards give the side pavement a nearer, readable silhouette.
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3(paving.x + 1.03f, foot + .26f, paving.z + .15f + i * 1.32f);
                Piece(root, $"Pilona_{i}", at, new Vector3(.085f, .52f, .085f), steel);
                Piece(root, $"Remate_Pilona_{i}", at + Vector3.up * .265f, new Vector3(.105f, .04f, .105f), box);
            }
        }

        private static void DressWindowDesk(Transform furniture)
        {
            if (furniture == null) return;
            var station = furniture.Find("Puesto_Ventanas_1");
            var desk = furniture.Find("Mesas_Ventanas_Tablero");
            if (station == null || desk == null) return;
            var screenTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Juego/Textures/SesionBloqueada1129.png");
            if (screenTexture == null) return;

            // This idle workstation has no clock or monitor light. Keep the other PCs intact.
            var stationPosition = station.localPosition;
            stationPosition.z = desk.localPosition.z - .65f;
            station.localPosition = stationPosition;
            station.Find("Monitor_Marco").gameObject.SetActive(false);
            station.Find("Monitor_Pantalla").gameObject.SetActive(false);
            station.Find("Monitor_Cuello").gameObject.SetActive(false);
            station.Find("Monitor_Pie").gameObject.SetActive(false);
            var previous = station.Find("Terminal_1129");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            var terminal = new GameObject("Terminal_1129").transform;
            terminal.SetParent(station, false);
            var caseMat = MaterialFor("TerminalPlastico1129", new Color(.237f, .232f, .187f), new Color(.038f, .036f, .024f));
            var trim = MaterialFor("TerminalGoma1129", new Color(.115f, .125f, .104f), new Color(.018f, .024f, .016f));
            Piece(terminal, "Pie_CRT", new Vector3(0, .023f, .11f), new Vector3(.31f, .045f, .25f), trim);
            Piece(terminal, "Carcasa_CRT", new Vector3(0, .214f, .105f), new Vector3(.47f, .34f, .23f), caseMat);
            Piece(terminal, "Marco_CRT", new Vector3(0, .222f, -.013f), new Vector3(.415f, .275f, .012f), trim);
            var display = new GameObject("Pantalla_Sesion_Bloqueada", typeof(MeshFilter), typeof(MeshRenderer));
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            display.GetComponent<MeshFilter>().sharedMesh = quad.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(quad);
            display.transform.SetParent(terminal, false);
            display.transform.localPosition = new Vector3(0, .228f, -.021f);
            display.transform.localScale = new Vector3(.372f, .234f, 1);
            var screenRenderer = display.GetComponent<MeshRenderer>();
            screenRenderer.shadowCastingMode = ShadowCastingMode.Off;
            var path = AssetRoot + "TerminalPantalla1129.mat";
            var screen = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (screen == null)
            {
                screen = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(screen, path);
            }
            screen.mainTexture = screenTexture;
            screenRenderer.sharedMaterial = screen;
            EditorUtility.SetDirty(screen);

            var chair = furniture.Find("Puesto_Ventanas_1_Silla");
            if (chair != null)
            {
                chair.localPosition = new Vector3(station.localPosition.x - 1.03f, chair.localPosition.y,
                    station.localPosition.z + .21f);
                chair.localRotation = Quaternion.Euler(0, 109f, 0);
            }

            var oldWear = furniture.Find("Canto_Gastado_Ventanas");
            if (oldWear != null) Object.DestroyImmediate(oldWear.gameObject);
            var wear = new GameObject("Canto_Gastado_Ventanas").transform;
            wear.SetParent(furniture, false);
            var edge = desk.localPosition + Vector3.left * (desk.localScale.x * .5f);
            var undercoat = MaterialFor("CantoMadera1129", new Color(.29f, .206f, .123f), new Color(.033f, .025f, .014f));
            for (int i = 0; i < 13; i++)
            {
                float along = -.93f + i * .24f + Mathf.Sin(i * 3.4f) * .085f;
                float width = .022f + Mathf.Abs(Mathf.Sin(i * 2.73f)) * .14f;
                Piece(wear, $"Marca_{i}", edge + new Vector3(-.0003f, .007f - (i % 4) * .004f, along),
                    new Vector3(.0015f, .002f + (i % 3) * .001f, width), undercoat);
            }
        }

        static Material MaterialFor(string name, Color color, Color emission)
        {
            var path = AssetRoot + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", .37f);
            mat.SetColor("_EmissionColor", emission);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void Piece(Transform parent, string name, Vector3 center, Vector3 size, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = center;
            obj.transform.localScale = size;
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
