using System.Linq;
using Lacetania.Roulette;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Lacetania.Editor
{
    internal static class RetroLook
    {
        private const string Materials = "Assets/Juego/Materials/";

        public static UniversalRendererData ConfigureRenderer(UniversalRendererData original)
        {
            const string path = Materials + "RauletteRetroRenderer.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (renderer == null)
            {
                renderer = Object.Instantiate(original);
                AssetDatabase.CreateAsset(renderer, path);
            }
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Materials + "RauletteRetro.shader");
            var material = GetMaterial(Materials + "RauletteRetro.mat", shader);
            var feature = renderer.rendererFeatures.OfType<FullScreenPassRendererFeature>().FirstOrDefault();
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                feature.name = "Grano y píxel de Raulette";
                AssetDatabase.AddObjectToAsset(feature, renderer);
                renderer.rendererFeatures.Add(feature);
            }
            var serialized = new SerializedObject(renderer);
            var featureMap = serialized.FindProperty("m_RendererFeatureMap");
            featureMap.arraySize = renderer.rendererFeatures.Count;
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId);
            featureMap.GetArrayElementAtIndex(renderer.rendererFeatures.IndexOf(feature)).longValue = localId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            feature.passMaterial = material;
            feature.requirements = ScriptableRenderPassInput.Depth;
            feature.Create();
            renderer.SetDirty();
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(renderer);
            return renderer;
        }

        public static void Apply(Camera camera, Transform table)
        {
            camera.GetUniversalAdditionalCameraData().SetRenderer(TableCameraRig.RetroRendererIndex);
            EditorUtility.SetDirty(camera.GetUniversalAdditionalCameraData());
            var surface = table.Find("Superficie_Gastada");
            if (surface == null) surface = table.Find("Tablero");
            MapSurface(surface.GetComponent<MeshFilter>());
            var material = GetMaterial(Materials + "MesaProfesores1129.mat", Shader.Find("Universal Render Pipeline/Lit"));
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Juego/Textures/MesaProfesores1129.png");
            material.SetFloat("_Smoothness", .15f);
            surface.GetComponent<Renderer>().sharedMaterial = material;
            EditorUtility.SetDirty(material);
            DressDesk(table);

            var room = GameObject.Find("Aula_Profesores_Referencia").transform;
            SetLocalLight(room, "Luz_calida_mesa", new Vector3(-.22f, 1.95f, -.13f), new Color(1, .85f, .69f), .61f, 2.15f);
            SetLocalLight(room, "Reflejo_cristal_aula", new Vector3(-1.25f, 1.67f, .35f),
                new Color(.54f, .72f, .82f), .21f, 2.45f);
            ArtEnvironment1129.Apply(room);
        }

        public static void DressMenu(Transform board)
        {
            var oldBoard = board.Find("Soporte_1129");
            if (oldBoard != null) Object.DestroyImmediate(oldBoard.gameObject);
            var group = board.Find("Placa_Titulo_Raulette");
            if (group == null)
            {
                group = new GameObject("Placa_Titulo_Raulette").transform;
                group.SetParent(board, false);
            }

            var title = board.Find("Titulo_Cartulina").GetComponent<TMPro.TextMeshPro>();
            title.color = new Color(.94f, .84f, .65f);
            title.characterSpacing = 3.5f;
            group.localPosition = new Vector3(title.transform.localPosition.x, title.transform.localPosition.y, 0f);

            var backing = DecorMaterial("PlacaTitulo1129", new Color(.105f, .105f, .087f));
            var rim = DecorMaterial("PlacaCanto1129", new Color(.19f, .16f, .12f));
            BoardPiece(group, "Placa", new Vector3(0f, 0f, .011f), new Vector3(1.12f, .205f, .016f), backing);
            BoardPiece(group, "Canto_superior", new Vector3(0f, .108f, .008f), new Vector3(1.146f, .013f, .026f), rim);
            BoardPiece(group, "Canto_inferior", new Vector3(0f, -.108f, .008f), new Vector3(1.146f, .013f, .026f), rim);
            BoardPiece(group, "Canto_izquierdo", new Vector3(-.567f, 0f, .008f), new Vector3(.013f, .205f, .026f), rim);
            BoardPiece(group, "Canto_derecho", new Vector3(.567f, 0f, .008f), new Vector3(.013f, .205f, .026f), rim);
        }

        private static void DressDesk(Transform table)
        {
            var group = table.Find("Lista_de_asistencia");
            if (group == null)
            {
                group = new GameObject("Lista_de_asistencia").transform;
                group.SetParent(table, false);
            }
            group.position = new Vector3(table.position.x - .439f, AulaEnvironment.TableSurfaceHeight(table), table.position.z + .536f);
            group.rotation = Quaternion.Euler(0f, 178f, 0f);
            var paper = DecorMaterial("PapelAsistencia1129", new Color(.71f, .66f, .53f));
            paper.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Juego/Textures/Asistencia1129.png");
            var oldPaper = DecorMaterial("PapelInferior1129", new Color(.47f, .425f, .34f));
            var baseSheet = BoardPiece(group, "Papel_inferior", new Vector3(.004f,.0007f,-.003f),
                new Vector3(.081f,.0014f,.063f), oldPaper);
            baseSheet.localRotation = Quaternion.Euler(0f, -6f, 0f);
            var sheet = BoardPiece(group, "Hoja_impresa", new Vector3(0f,.0019f,.003f),
                new Vector3(.083f,.065f,1f), paper, PrimitiveType.Quad);
            sheet.localRotation = Quaternion.Euler(90f, 3f, 0f);

            var pencil = group.Find("Lapiz_corto");
            if (pencil == null)
            {
                pencil = new GameObject("Lapiz_corto").transform;
                pencil.SetParent(group, false);
            }
            pencil.localPosition = new Vector3(.006f,.0045f,-.014f);
            pencil.localRotation = Quaternion.Euler(0f, -16f, 0f);
            BoardPiece(pencil, "Cuerpo", Vector3.zero, new Vector3(.061f,.005f,.005f),
                DecorMaterial("LapizMostaza1129", new Color(.42f, .30f, .12f)));
            BoardPiece(pencil, "Madera", new Vector3(.032f,0f,0f), new Vector3(.007f,.0038f,.0038f),
                DecorMaterial("LapizMadera1129", new Color(.46f, .34f, .21f)));
            BoardPiece(pencil, "Grafito", new Vector3(.036f,0f,0f), new Vector3(.004f,.002f,.002f),
                DecorMaterial("LapizGrafito1129", new Color(.085f, .075f, .063f)));

            float surfaceY = AulaEnvironment.TableSurfaceHeight(table) + .0012f;
            PlaceDeskPrint(table, surfaceY, "ParteIncidencias1129", Vector2.zero, new Vector2(.232f, .266f), -10f);
            PlaceDeskPrint(table, surfaceY, "TarjetaJugador1", new Vector2(0, -.535f), new Vector2(.144f, .069f), 0f);
            PlaceDeskPrint(table, surfaceY, "TarjetaJugador2", new Vector2(0, .535f), new Vector2(.144f, .069f), 180f);
        }

        private static void PlaceDeskPrint(Transform table, float surfaceY, string name, Vector2 offset, Vector2 size, float yaw)
        {
            var material = DecorMaterial(name, Color.white);
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Juego/Textures/" + name + ".png");
            var print = BoardPiece(table, name, Vector3.zero, new Vector3(size.x, size.y, 1f), material, PrimitiveType.Quad);
            print.position = new Vector3(table.position.x + offset.x, surfaceY, table.position.z + offset.y);
            print.rotation = Quaternion.Euler(90f, yaw, 0f);
            var renderer = print.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Material DecorMaterial(string name, Color color)
        {
            var material = GetMaterial(Materials + name + ".mat", Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            material.SetFloat("_Smoothness", .08f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Transform BoardPiece(Transform parent, string name, Vector3 position, Vector3 scale, Material material,
            PrimitiveType primitive = PrimitiveType.Cube)
        {
            var piece = parent.Find(name);
            if (piece == null)
            {
                piece = GameObject.CreatePrimitive(primitive).transform;
                piece.name = name;
                piece.SetParent(parent, false);
                Object.DestroyImmediate(piece.GetComponent<Collider>());
            }
            piece.localPosition = position;
            piece.localScale = scale;
            piece.GetComponent<Renderer>().sharedMaterial = material;
            return piece;
        }

        private static Texture2D NoticeBoardTexture()
        {
            const string path = "Assets/Juego/Textures/Tablon1129.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (saved != null) return saved;
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true) { name = "Tablón de corcho", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            var random = new System.Random(1129);
            var cork = new Color(.34f, .25f, .166f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float fine = Mathf.PerlinNoise(x * .71f, y * .71f);
                float knots = Mathf.PerlinNoise(x * .13f, y * .14f);
                float stains = Mathf.PerlinNoise(x * .021f, y * .023f);
                pixels[y * size + x] = cork * (.65f + .16f * (float)random.NextDouble() + .22f * fine +
                    .23f * knots + .14f * stains);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true);
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }

        public static void LightDoor(Transform door)
        {
            SetLocalLight(door.parent, "Relleno_entrada", new Vector3(door.position.x - .28f, 1.76f, door.position.z - .68f),
                new Color(1, .84f, .66f), .44f, 1.95f);
        }

        private static void SetLocalLight(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
        {
            var light = parent.Find(name)?.GetComponent<Light>();
            if (light == null)
            {
                light = new GameObject(name).AddComponent<Light>();
                light.transform.SetParent(parent);
            }
            light.transform.position = position;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
        }

        private static void MapSurface(MeshFilter surface)
        {
            const string path = Materials + "MesaPintadaRetroMesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = Object.Instantiate(surface.sharedMesh);
                mesh.name = "Tablero con UV de pintura";
                var vertices = mesh.vertices;
                var normals = mesh.normals;
                var uv = mesh.uv;
                var bounds = mesh.bounds;
                for (int i = 0; i < vertices.Length; i++)
                    if (normals[i].y > .9f)
                        uv[i] = new Vector2(Mathf.InverseLerp(bounds.min.x, bounds.max.x, vertices[i].x),
                            Mathf.InverseLerp(bounds.min.z, bounds.max.z, vertices[i].z));
                mesh.uv = uv;
                AssetDatabase.CreateAsset(mesh, path);
            }
            surface.sharedMesh = mesh;
        }

        private static Material GetMaterial(string path, Shader shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Texture2D PaintedTexture()
        {
            const string path = "Assets/Juego/Textures/MesaPintada1129.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (saved != null) return saved;

            const int size = 512;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true) { name = "Mesa pintada y gastada", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            var random = new System.Random(1129);
            var olive = new Color(.236f, .272f, .188f);
            var paint = new Color(.67f, .606f, .448f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size;
                float v = (y + .5f) / size;
                float wear = Mathf.PerlinNoise(x * .022f, y * .036f);
                float speckle = (float)random.NextDouble();
                float scuff = Mathf.PerlinNoise(x * .19f, y * .013f);
                float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                float handLane = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .26f, Mathf.Min(v, 1 - v)));
                float lip = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.018f, .10f, edge));
                float wornPatch = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.43f, .82f, wear + .19f * lip + .11f * handLane));
                Color color = olive * (.84f + .21f * wear + .14f * scuff + .09f * speckle);
                color = Color.Lerp(color, new Color(.37f, .286f, .174f), wornPatch * (.16f + .48f * lip + .24f * handLane));
                float scratch = Mathf.PerlinNoise(x * .61f + y * .065f, y * .031f);
                color *= 1 - .20f * Mathf.InverseLerp(.76f, .91f, scratch) * (.31f + .69f * handLane);
                float distance = Mathf.Abs(edge - .033f);
                distance = Mathf.Min(distance, Mathf.Abs(v - .5f));
                float radius = new Vector2(u - .5f, (v - .5f) * 1.26f).magnitude;
                distance = Mathf.Min(distance, Mathf.Abs(radius - .195f));
                if (edge > .033f && edge < .24f)
                {
                    float lane = Mathf.Min(v, 1 - v);
                    if (lane < .22f) distance = Mathf.Min(distance, Mathf.Abs(u - .23f), Mathf.Abs(u - .77f));
                    if (u < .23f || u > .77f) distance = Mathf.Min(distance, Mathf.Abs(lane - .22f));
                }
                float line = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.0010f, .0031f, distance));
                pixels[y * size + x] = Color.Lerp(color, paint, line * (.52f + .29f * speckle) * (1 - .59f * wornPatch));
            }
            texture.SetPixels32(pixels);
            texture.Apply(true);
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }
    }
}
