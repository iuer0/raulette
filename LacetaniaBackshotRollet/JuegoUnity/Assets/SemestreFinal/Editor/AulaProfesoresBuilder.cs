// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using System.IO;
using System.Linq;
using SemestreFinal.Core;
using SemestreFinal.Lighting;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static SemestreFinal.Editor.InstitutoEditorUtils;
using static SemestreFinal.Editor.MainMenuSceneBuilder;
using Pal = SemestreFinal.Editor.InstitutoPalette;

namespace SemestreFinal.Editor
{
    /// <summary>
    /// Propuesta de escenario de gameplay: el aula de profesores del instituto, de noche, con la mesa de juego
    /// para dos jugadores enfrentados (alternativa A "mesa en el centro", ver Docs/escenario-aula-profesores.md).
    /// Menú: Semestre Final ▸ Build Aula Profesores (propuesta).
    /// </summary>
    /// <remarks>
    /// Blockout con primitivas y la misma receta visual que el menú (paleta, texturas de detalle, fluorescentes,
    /// polvo en la luz y VP_Instituto_Base). Las medidas salen de las fotos: son aproximadas y están arriba
    /// como constantes para corregirlas al medir el aula real.
    /// Ejes: +Z = de la puerta hacia la ventana del fondo; X = 0 pared del corcho, X = W pared de ventanas.
    /// Las cámaras de "Camaras_Propuesta" son solo encuadres de referencia (desactivadas): no hay lógica de cámara.
    /// </remarks>
    public static class AulaProfesoresBuilder
    {
        private const string ScenePath = "Assets/SemestreFinal/Scenes/AulaProfesores.unity";
        /// <summary>Escena de la partida del proyecto del equipo (Última Bala). Si existe, la llegada termina pasando a ella.</summary>
        private const string GameScenePath = "Assets/Juego/Scenes/Juego.unity";
        private const string ProfilePath = "Assets/SemestreFinal/Settings/VP_Instituto_Base.asset";

        // --- Aula (metros, aproximado a partir de las fotos) ---
        private const float W = 5.2f, L = 11f, H = 2.75f, ZocaloTop = 0.9f;
        private const float WinZ0 = 8.0f, WinZ1 = 10.8f, WinY0 = 0.9f, WinY1 = 2.3f; // Ventana de la pared larga: solo al fondo (fotos 2026-10-22).
        private const float FarWinX0 = 1.0f, FarWinX1 = 4.4f;                           // Ventana del fondo.
        // Puerta A (por la que entra el jugador): en la pared derecha, pegada a la esquina de la pared de entrada;
        // abierta hacia dentro, la hoja queda contra la pared de entrada (panorámica del aula real).
        // Puerta B: la única de la pared de entrada, cerrada, con el split del aire encima; a su derecha, taquillas de 3 columnas.
        private const float DoorZ0 = 0.12f, DoorZ1 = 1.02f, DoorH = 2.1f;
        private const float DoorBX0 = 0.8f, DoorBX1 = 1.7f;
        private const float DoorMidZ = (DoorZ0 + DoorZ1) * 0.5f;
        private const float DeskDepth = 0.75f, DeskHeight = 0.75f;
        private const float LampX = 3.0f, LampY = H - 0.08f;

        // --- Mesa de juego ---
        // Cerca de la ventana del fondo (petición del equipo): el jugador 2 queda a ~1 m de ella.
        private static readonly Vector3 TableCenter = new Vector3(2.6f, 0f, 8.3f);
        // Casi cuadrada y con los jugadores cerca (referencia: Buckshot Roulette). La de 1,8 m se veía muy estirada.
        private const float TableLength = 1.3f, TableWidth = 1.05f, TableHeight = 0.90f; // Más alta de lo normal (petición del equipo): en el plano D tapa al jugador 2 hasta la cintura.

        private static readonly Color Ink = Hex("#1A1A1C");
        private static readonly Color NightSky = Hex("#0C121B");

        [MenuItem("Semestre Final/Build Aula Profesores (propuesta)")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null && !Application.isBatchMode &&
                !EditorUtility.DisplayDialog("Aula de profesores", $"{ScenePath} ya existe. ¿Sobrescribir?", "Sobrescribir", "Cancelar"))
                return;

            ResetCaches();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ConfigureEnvironment();
            BuildRoom(Group("Arquitectura"));
            BuildFurniture(Group("Mobiliario"));
            BuildGameZone(Group("Zona_De_Juego"));
            BuildLights(Group("Iluminacion"));
            BuildExterior(Group("Exterior_Noche"));
            InstitutoAmbience.BuildDustOnly(Group("Ambiente"));
            BuildCameraMarkers(Group("Camaras_Propuesta"));
            BuildIntro(Group("Intro_Llegada"));
            BuildVolume();

            EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Instituto] Aula de profesores generada en {ScenePath}.");
        }

        // =====================================================================
        // Entorno: noche, ambiente casi negro, niebla para que el exterior se funda.
        // =====================================================================

        private static void ConfigureEnvironment()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Hex("#0B0D10");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = NightSky; // La noche de ciudad nunca es negra del todo.
            RenderSettings.fogStartDistance = 12f; // La calle (a 5–10 m) se ve; el edificio de enfrente se funde.
            RenderSettings.fogEndDistance = 40f;
            RenderSettings.reflectionIntensity = 0.4f;

            var lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>("Assets/SemestreFinal/Settings/LS_Instituto.lighting");
            if (lighting != null) Lightmapping.lightingSettings = lighting;
        }

        // =====================================================================
        // Arquitectura
        // =====================================================================

        private static void BuildRoom(Transform p)
        {
            Box("Suelo_Terrazo", p, new Vector3(W * 0.5f, -0.05f, L * 0.5f), new Vector3(W, 0.1f, L), Pal.Terrazo);
            Box("Techo_Losas", p, new Vector3(W * 0.5f, H + 0.05f, L * 0.5f), new Vector3(W, 0.1f, L), Pal.TechoAula);

            // Pared del corcho (izquierda) y pared de la puerta.
            Wall("Pared_Corcho", p, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, L), 0f, H, Vector3.left);
            Wall("Pared_Entrada_Esquina", p, new Vector3(0f, 0f, 0f), new Vector3(DoorBX0, 0f, 0f), 0f, H, Vector3.back);
            Wall("Pared_Entrada_DintelB", p, new Vector3(DoorBX0, 0f, 0f), new Vector3(DoorBX1, 0f, 0f), DoorH, H, Vector3.back);
            Wall("Pared_Entrada_Derecha", p, new Vector3(DoorBX1, 0f, 0f), new Vector3(W, 0f, 0f), 0f, H, Vector3.back);

            // Puerta A, la de entrada (pared derecha): abierta hacia dentro, bisagra en la esquina, hoja contra la pared de entrada.
            SideDoorFrame("PuertaA", p, DoorZ0, DoorZ1);
            var leafA = Group("PuertaA_Hoja", p, new Vector3(W - 0.03f, 0f, DoorZ0 - 0.02f), Quaternion.Euler(0f, -85f, 0f));
            Box("Hoja", leafA, new Vector3(0f, DoorH * 0.5f, (DoorZ1 - DoorZ0) * 0.5f), new Vector3(0.04f, DoorH - 0.02f, DoorZ1 - DoorZ0 - 0.02f), Pal.Canaleta);
            Box("Manilla", leafA, new Vector3(0.035f, 1.0f, DoorZ1 - DoorZ0 - 0.1f), new Vector3(0.04f, 0.025f, 0.12f), Pal.MetalGris, collider: false);
            // Pasillo oscuro al otro lado de la puerta abierta.
            Box("Pasillo_Suelo", p, new Vector3(W + 1.0f, -0.05f, (DoorZ0 + DoorZ1) * 0.5f), new Vector3(2f, 0.1f, 3f), Pal.Terrazo);
            Box("Pasillo_Pared", p, new Vector3(W + 2.05f, H * 0.5f, (DoorZ0 + DoorZ1) * 0.5f), new Vector3(0.1f, H, 3f), Pal.ParedAula);
            Box("Pasillo_Techo", p, new Vector3(W + 1.0f, H + 0.05f, (DoorZ0 + DoorZ1) * 0.5f), new Vector3(2f, 0.1f, 3f), Pal.TechoAula);

            // Puerta B: cerrada.
            DoorFrame("PuertaB", p, DoorBX0, DoorBX1);
            Box("PuertaB_Hoja", p, new Vector3((DoorBX0 + DoorBX1) * 0.5f, DoorH * 0.5f, -0.03f), new Vector3(DoorBX1 - DoorBX0, DoorH, 0.05f), Pal.Canaleta);
            Box("PuertaB_Manilla", p, new Vector3(DoorBX1 - 0.12f, 1.0f, 0.01f), new Vector3(0.12f, 0.025f, 0.04f), Pal.MetalGris, collider: false);

            // Falso techo (conducto) a lo largo de la pared del corcho, y pilar blanco tras la fuente de agua.
            Box("Falso_Techo_Conducto", p, new Vector3(0.22f, H - 0.15f, L * 0.5f), new Vector3(0.44f, 0.3f, L), Pal.ParedAula);
            Box("Pilar_Corcho", p, new Vector3(0.16f, H * 0.5f, 2.35f), new Vector3(0.32f, H, 0.4f), Pal.ParedAula);

            // Pared de ventanas (derecha): la calle y la farola.
            Wall("Pared_Ventanas_Esquina", p, new Vector3(W, 0f, 0f), new Vector3(W, 0f, DoorZ0), 0f, H, Vector3.right);
            Wall("Pared_Ventanas_DintelA", p, new Vector3(W, 0f, DoorZ0), new Vector3(W, 0f, DoorZ1), DoorH, H, Vector3.right);
            Wall("Pared_Ventanas_A", p, new Vector3(W, 0f, DoorZ1), new Vector3(W, 0f, WinZ0), 0f, H, Vector3.right);
            Wall("Pared_Ventanas_Antepecho", p, new Vector3(W, 0f, WinZ0), new Vector3(W, 0f, WinZ1), 0f, WinY0, Vector3.right);
            Wall("Pared_Ventanas_Dintel", p, new Vector3(W, 0f, WinZ0), new Vector3(W, 0f, WinZ1), WinY1, H, Vector3.right);
            Wall("Pared_Ventanas_B", p, new Vector3(W, 0f, WinZ1), new Vector3(W, 0f, L), 0f, H, Vector3.right);
            Window("Ventanal_Calle", p, new Vector3(W, 0f, WinZ0), new Vector3(W, 0f, WinZ1), 1.5f);

            // Pared del fondo con ventana y persiana medio bajada.
            Wall("Pared_Fondo_A", p, new Vector3(0f, 0f, L), new Vector3(FarWinX0, 0f, L), 0f, H, Vector3.forward);
            Wall("Pared_Fondo_Antepecho", p, new Vector3(FarWinX0, 0f, L), new Vector3(FarWinX1, 0f, L), 0f, WinY0, Vector3.forward);
            Wall("Pared_Fondo_Dintel", p, new Vector3(FarWinX0, 0f, L), new Vector3(FarWinX1, 0f, L), WinY1, H, Vector3.forward);
            Wall("Pared_Fondo_B", p, new Vector3(FarWinX1, 0f, L), new Vector3(W, 0f, L), 0f, H, Vector3.forward);
            Window("Ventana_Fondo", p, new Vector3(FarWinX0, 0f, L), new Vector3(FarWinX1, 0f, L), 1.15f);
            Box("Persiana_Fondo", p, new Vector3((FarWinX0 + FarWinX1) * 0.5f, WinY1 - 0.22f, L - 0.07f),
                new Vector3(FarWinX1 - FarWinX0 - 0.05f, 0.44f, 0.01f), Pal.Persiana, collider: false);

            // Canaleta blanca de enchufes a la altura del zócalo (en las fotos recorre las paredes).
            Box("Canaleta_Corcho", p, new Vector3(0.025f, ZocaloTop + 0.06f, L * 0.5f), new Vector3(0.05f, 0.08f, L - 0.1f), Pal.Canaleta, collider: false);
            Box("Canaleta_Ventanas", p, new Vector3(W - 0.025f, ZocaloTop + 0.06f, (DoorZ1 + WinZ0) * 0.5f), new Vector3(0.05f, 0.08f, WinZ0 - DoorZ1 - 0.1f), Pal.Canaleta, collider: false);

            // Radiadores bajo las ventanas.
            foreach (float z0 in new[] { 8.3f, 9.6f })
                for (int i = 0; i < 14; i++)
                    Box($"Radiador_{z0:0.0}_{i:00}", p, new Vector3(W - 0.07f, 0.48f, z0 + i * 0.07f), new Vector3(0.07f, 0.56f, 0.05f), Pal.Radiador);
        }

        /// <summary>Marco blanco de una puerta de la pared de entrada (z = 0).</summary>
        private static void DoorFrame(string name, Transform p, float x0, float x1)
        {
            const float t = 0.06f;
            Box($"{name}_Marco_Izq", p, new Vector3(x0 - t * 0.5f, DoorH * 0.5f, 0.01f), new Vector3(t, DoorH, 0.14f), Pal.Canaleta, collider: false);
            Box($"{name}_Marco_Der", p, new Vector3(x1 + t * 0.5f, DoorH * 0.5f, 0.01f), new Vector3(t, DoorH, 0.14f), Pal.Canaleta, collider: false);
            Box($"{name}_Marco_Sup", p, new Vector3((x0 + x1) * 0.5f, DoorH + t * 0.5f, 0.01f), new Vector3(x1 - x0 + t * 2f, t, 0.14f), Pal.Canaleta, collider: false);
        }

        /// <summary>Marco blanco de una puerta de la pared derecha (x = W).</summary>
        private static void SideDoorFrame(string name, Transform p, float z0, float z1)
        {
            const float t = 0.06f;
            Box($"{name}_Marco_Ini", p, new Vector3(W - 0.01f, DoorH * 0.5f, z0 - t * 0.5f), new Vector3(0.14f, DoorH, t), Pal.Canaleta, collider: false);
            Box($"{name}_Marco_Fin", p, new Vector3(W - 0.01f, DoorH * 0.5f, z1 + t * 0.5f), new Vector3(0.14f, DoorH, t), Pal.Canaleta, collider: false);
            Box($"{name}_Marco_Sup", p, new Vector3(W - 0.01f, DoorH + t * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.14f, t, z1 - z0 + t * 2f), Pal.Canaleta, collider: false);
        }

        /// <summary>Pared entre dos puntos de su cara interior, con zócalo burdeos hasta 0,9 m (como en las fotos).</summary>
        private static void Wall(string name, Transform p, Vector3 a, Vector3 b, float y0, float y1, Vector3 outward)
        {
            var mid = (a + b) * 0.5f + outward * 0.05f;
            float length = Vector3.Distance(a, b);
            bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);

            void Part(string partName, float lo, float hi, Material material)
            {
                if (hi - lo < 0.001f) return;
                var size = alongX ? new Vector3(length, hi - lo, 0.1f) : new Vector3(0.1f, hi - lo, length);
                Box(partName, p, mid + Vector3.up * ((lo + hi) * 0.5f), size, material);
            }

            Part(name + "_Zocalo", y0, Mathf.Min(y1, ZocaloTop), Pal.ZocaloBurdeos);
            Part(name, Mathf.Max(y0, ZocaloTop), y1, Pal.ParedAula);
        }

        private static void Window(string name, Transform p, Vector3 a, Vector3 b, float mullionStep)
        {
            bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
            float length = Vector3.Distance(a, b), h = WinY1 - WinY0, yc = (WinY0 + WinY1) * 0.5f;
            var mid = (a + b) * 0.5f;
            var along = (b - a).normalized;

            Box($"{name}_Cristal", p, mid + Vector3.up * yc, alongX ? new Vector3(length, h, 0.01f) : new Vector3(0.01f, h, length),
                Pal.Cristal, collider: false);
            foreach (float y in new[] { WinY0 + 0.03f, WinY1 - 0.03f })
                Box($"{name}_Marco_{y:0.00}", p, mid + Vector3.up * y, alongX ? new Vector3(length, 0.06f, 0.08f) : new Vector3(0.08f, 0.06f, length),
                    Pal.VentanaMarco, collider: false);
            for (float d = 0f; d <= length + 0.01f; d += mullionStep)
                Box($"{name}_Montante_{d:0.0}", p, a + along * d + Vector3.up * yc, new Vector3(0.06f, h, 0.06f), Pal.VentanaMarco, collider: false);
        }

        // =====================================================================
        // Mobiliario original del aula (fotos): mesas corridas con ordenadores, taquillas azules,
        // armario rack, garrafas, tablón de corcho. Sin marcas reales ni personas.
        // =====================================================================

        private static void BuildFurniture(Transform p)
        {
            // Distribución de las fotos del aula real (2026-10-22), mirando desde la puerta A hacia la ventana:
            // izquierda (x = 0): archivador, rack, fuente de agua, pilar, mesa corrida con ordenadores y corcho;
            // derecha (x = W): encimera del microondas, garrafas, mesita, taquillas, mesa gris y, bajo la ventana, ordenadores;
            // centro: mesa redonda. Sin personas ni objetos sueltos insignificantes.

            // --- Pared izquierda ---
            FilingCabinet(p, new Vector3(0.3f, 0f, 0.33f));
            ServerRack(p, new Vector3(0.33f, 0f, 1.12f));
            WaterCooler(p, new Vector3(0.24f, 0f, 1.85f));
            DeskRun("Mesas_Corcho", p, new Vector3(0f, 0f, 2.6f), new Vector3(0f, 0f, 10.9f), Vector3.right);
            float[] leftZ = { 3.3f, 4.7f, 6.1f };
            for (int i = 0; i < leftZ.Length; i++)
                Workstation($"Puesto_Corcho_{i}", p, new Vector3(0f, 0f, leftZ[i]), -90f, screenOn: i == 1, chairOffset: i == 2 ? 0.45f : 0f, chairYaw: i == 2 ? -60f : -90f);
            // Pasado el corcho, hacia la ventana: dos ordenadores juntos (uno encendido) con una sola silla (foto del rack).
            // Easter egg: pegatina "MM" de inventario en la torre del ordenador encendido, junto a la mesa de juego.
            Workstation("Puesto_Corcho_3", p, new Vector3(0f, 0f, 7.15f), -90f, screenOn: true, chairOffset: 0f, chairYaw: -80f,
                sticker: "<b>MM</b>\n<size=55%>INV. 1129</size>");
            Workstation("Puesto_Corcho_4", p, new Vector3(0f, 0f, 7.85f), -90f, screenOn: false, chairOffset: 0f, chairYaw: -90f, chair: false);
            Workstation("Puesto_Corcho_Fondo", p, new Vector3(0f, 0f, 10.2f), -90f, screenOn: false, chairOffset: 0.1f, chairYaw: -100f);
            NoticeBoard(p);

            // --- Pared derecha ---
            KitchenCounter(p, DoorZ1 + 0.25f, 2.9f); // Justo después de la puerta A.
            WaterRack(p, new Vector3(W - 0.3f, 0f, 3.4f));
            Cylinder("Cubo_Negro", p, new Vector3(4.4f, 0.15f, 3.05f), new Vector3(0.3f, 0.15f, 0.3f), Pal.PlasticoNegro);
            DeskRun("Mesa_Taquillas", p, new Vector3(W, 0f, 3.95f), new Vector3(W, 0f, 4.75f), Vector3.left);
            Workstation("Puesto_Taquillas", p, new Vector3(W, 0f, 4.35f), 90f, screenOn: false, chairOffset: 0f, chairYaw: 110f);
            // Easter egg: entre las etiquetas en blanco, una taquilla tiene dueño.
            Lockers("Taquillas_A", p, new Vector3(W - 0.25f, 0f, 5.7f), 90f, 4, 5, new Vector2Int(2, 2), "MasterMind");
            Box("Cajas_Taquillas_1", p, new Vector3(W - 0.3f, 2.05f, 5.0f), new Vector3(0.42f, 0.3f, 0.55f), Pal.Carton);
            Box("Cajas_Taquillas_2", p, new Vector3(W - 0.28f, 2.02f, 5.65f), new Vector3(0.38f, 0.24f, 0.45f), Pal.Carton);
            Box("Cajas_Taquillas_3", p, new Vector3(W - 0.3f, 2.25f, 5.1f), new Vector3(0.36f, 0.18f, 0.4f), Pal.Carton)
                .transform.localRotation = Quaternion.Euler(0f, 8f, 0f);
            Box("Cajas_Taquillas_4", p, new Vector3(W - 0.3f, 2.0f, 6.25f), new Vector3(0.4f, 0.2f, 0.5f), Pal.Carton);
            // Mesa gris con dos monitores y torre, junto a las taquillas.
            DeskRun("Mesa_Gris", p, new Vector3(W, 0f, 6.75f), new Vector3(W, 0f, 7.95f), Vector3.left, Pal.MesaGris);
            Workstation("Puesto_Gris_1", p, new Vector3(W, 0f, 7.1f), 90f, screenOn: false, chairOffset: 0.2f, chairYaw: 75f);
            Workstation("Puesto_Gris_2", p, new Vector3(W, 0f, 7.65f), 90f, screenOn: false, chairOffset: 0f, chairYaw: 90f, chair: false);
            // Bajo la ventana: mesa corrida con ordenadores.
            DeskRun("Mesas_Ventana", p, new Vector3(W, 0f, 8.05f), new Vector3(W, 0f, 10.9f), Vector3.left);
            Workstation("Puesto_Ventana_1", p, new Vector3(W, 0f, 8.7f), 90f, screenOn: false, chairOffset: 0f, chairYaw: 90f);
            Workstation("Puesto_Ventana_2", p, new Vector3(W, 0f, 10.1f), 90f, screenOn: true, chairOffset: 0f, chairYaw: 90f);

            // --- Pared de entrada: taquillas de 3 columnas entre las dos puertas ---
            Lockers("Taquillas_B", p, new Vector3(2.65f, 0f, 0.25f), 180f, 3, 5);
            Box("Cajas_TaquillasB_1", p, new Vector3(2.4f, 2.04f, 0.28f), new Vector3(0.5f, 0.28f, 0.4f), Pal.Carton);
            Box("Cajas_TaquillasB_2", p, new Vector3(2.95f, 2.0f, 0.25f), new Vector3(0.35f, 0.2f, 0.35f), Pal.Carton)
                .transform.localRotation = Quaternion.Euler(0f, -10f, 0f);

            // --- Centro: mesa redonda blanca con pie de madera en cruz ---
            RoundTable(p, new Vector3(2.3f, 0f, 4.9f));
            OfficeChair("Silla_Redonda_1", p, new Vector3(2.15f, 0f, 4.15f), 10f, highBack: false);
            OfficeChair("Silla_Redonda_2", p, new Vector3(1.6f, 0f, 5.55f), 140f, highBack: false);

            // Papeles, carpetas y tazas en las mesas de trabajo (uso diario, no abandono).
            Clutter(p);

            // Split del aire acondicionado sobre la puerta B y señal de salida sobre la puerta A.
            Box("AireAcondicionado", p, new Vector3((DoorBX0 + DoorBX1) * 0.5f, 2.42f, 0.12f), new Vector3(0.85f, 0.28f, 0.2f), Pal.Canaleta);
            Box("Senal_Salida", p, new Vector3(W - 0.04f, 2.32f, DoorMidZ), new Vector3(0.06f, 0.15f, 0.36f), Pal.SenalSalida, isStatic: false);
            var exit = Group("Senal_Salida_Texto", p, new Vector3(W - 0.075f, 2.32f, DoorMidZ), Quaternion.Euler(0f, 90f, 0f));
            Text("Texto", exit, Vector3.zero, "SALIDA", new Vector2(0.3f, 0.1f), Hex("#E8F5EC"));
            Box("LuzEmergencia", p, new Vector3(W - 0.04f, 2.35f, DoorZ1 + 0.4f), new Vector3(0.07f, 0.09f, 0.3f), Pal.LuzEmergencia);

            // Reloj de pared del instituto: el mismo de siempre, sin el 11 y parado a las 11:29.
            WallClock(p, new Vector3((FarWinX1 + W) * 0.5f, 2.15f, L - 0.02f));
        }

        /// <summary>Archivador metálico beige de 4 cajones en la esquina, con impresora y monitor encima (frente hacia +Z).</summary>
        private static void FilingCabinet(Transform p, Vector3 basePos)
        {
            var root = Group("Archivador", p, basePos, Quaternion.identity);
            Box("Cuerpo", root, new Vector3(0f, 0.52f, 0f), new Vector3(0.48f, 1.04f, 0.62f), Pal.Archivador);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.14f + i * 0.255f;
                Box($"Cajon_{i}", root, new Vector3(0f, y, 0.312f), new Vector3(0.44f, 0.23f, 0.01f), Pal.Archivador, collider: false);
                Box($"Tirador_{i}", root, new Vector3(0f, y + 0.07f, 0.322f), new Vector3(0.14f, 0.02f, 0.02f), Pal.MetalGris, collider: false);
            }
            Box("Impresora", root, new Vector3(0.02f, 1.17f, -0.04f), new Vector3(0.44f, 0.26f, 0.42f), Pal.PlasticoNegro);
            Box("Impresora_Bandeja", root, new Vector3(0.02f, 1.21f, 0.2f), new Vector3(0.36f, 0.02f, 0.12f), Pal.PlasticoNegro, collider: false);
        }

        /// <summary>Armario rack de red, negro, puerta de cristal oscuro con la maraña de cables detrás; cajas encima. Frente hacia +X.</summary>
        private static void ServerRack(Transform p, Vector3 basePos)
        {
            var root = Group("Armario_Rack", p, basePos, Quaternion.identity);
            Box("Cuerpo", root, new Vector3(0f, 1.0f, 0f), new Vector3(0.62f, 2.0f, 0.7f), Pal.PlasticoNegro);
            Box("Puerta_Cristal", root, new Vector3(0.315f, 1.0f, 0f), new Vector3(0.01f, 1.85f, 0.6f), Pal.Cristal, collider: false);
            // Paneles de conexiones y cables naranjas y amarillos (lo que se ve tras el cristal en las fotos).
            for (int i = 0; i < 7; i++)
            {
                float y = 0.55f + i * 0.17f;
                Box($"Panel_{i}", root, new Vector3(0.25f, y, 0f), new Vector3(0.03f, 0.05f, 0.5f), Pal.MetalGris, collider: false);
                Box($"Cables_{i}", root, new Vector3(0.28f, y - 0.05f, (i % 2 == 0 ? 0.04f : -0.05f)), new Vector3(0.03f, 0.07f, 0.4f),
                    i % 3 == 1 ? Pal.CableAmarillo : Pal.CableNaranja, collider: false);
            }
            Box("SAI", root, new Vector3(0.2f, 0.18f, 0f), new Vector3(0.2f, 0.22f, 0.45f), Pal.PlasticoNegro, collider: false);
            Box("SAI_Led", root, new Vector3(0.305f, 0.24f, 0.12f), new Vector3(0.005f, 0.015f, 0.015f), Pal.LedRojo, collider: false, isStatic: false);
            Box("Cajas_1", root, new Vector3(0f, 2.13f, 0f), new Vector3(0.55f, 0.26f, 0.65f), Pal.Carton);
            Box("Cajas_2", root, new Vector3(0.02f, 2.33f, -0.05f), new Vector3(0.5f, 0.12f, 0.55f), Pal.Carton)
                .transform.localRotation = Quaternion.Euler(0f, -6f, 0f);
        }

        /// <summary>Fuente de agua con garrafa azul boca abajo.</summary>
        private static void WaterCooler(Transform p, Vector3 basePos)
        {
            var root = Group("Fuente_Agua", p, basePos, Quaternion.identity);
            Box("Cuerpo", root, new Vector3(0f, 0.5f, 0f), new Vector3(0.3f, 1.0f, 0.3f), Pal.Canaleta);
            Box("Panel_Azul", root, new Vector3(0.152f, 0.62f, 0f), new Vector3(0.005f, 0.22f, 0.12f), Pal.PapeleraAzul, collider: false);
            Box("Grifos", root, new Vector3(0.16f, 0.82f, 0f), new Vector3(0.04f, 0.04f, 0.16f), Pal.MetalGris, collider: false);
            Cylinder("Garrafa", root, new Vector3(0f, 1.2f, 0f), new Vector3(0.26f, 0.2f, 0.26f), Pal.Garrafa);
        }

        /// <summary>Encimera de madera (mesa) en la pared derecha con microondas, hervidor, termo y papelera azul debajo.</summary>
        private static void KitchenCounter(Transform p, float z0, float z1)
        {
            DeskRun("Encimera", p, new Vector3(W, 0f, z0), new Vector3(W, 0f, z1), Vector3.left, Pal.Encimera, depth: 0.6f);
            float top = DeskHeight;
            var micro = Group("Microondas", p, new Vector3(W - 0.3f, top, 2.25f), Quaternion.Euler(0f, -90f, 0f)); // Frente hacia -X.
            Box("Cuerpo", micro, new Vector3(0f, 0.14f, 0f), new Vector3(0.48f, 0.28f, 0.36f), Pal.Canaleta);
            Box("Cristal", micro, new Vector3(-0.05f, 0.14f, 0.181f), new Vector3(0.3f, 0.18f, 0.005f), Pal.PantallaApagada, collider: false);
            Box("Mandos", micro, new Vector3(0.17f, 0.14f, 0.181f), new Vector3(0.1f, 0.22f, 0.005f), Pal.MetalGris, collider: false);
            Cylinder("Hervidor", p, new Vector3(W - 0.3f, top + 0.11f, 2.68f), new Vector3(0.16f, 0.11f, 0.16f), Pal.Canaleta);
            Cylinder("Termo", p, new Vector3(W - 0.25f, top + 0.15f, 1.85f), new Vector3(0.13f, 0.15f, 0.13f), Pal.PlasticoNegro);
            Cylinder("Rollo_Papel", p, new Vector3(W - 0.25f, top + 0.12f, 1.55f), new Vector3(0.12f, 0.12f, 0.12f), Pal.Papel);
            Cylinder("Papelera_Azul", p, new Vector3(W - 0.3f, 0.3f, 1.6f), new Vector3(0.4f, 0.3f, 0.4f), Pal.PapeleraAzul);
            OfficeChair("Silla_Encimera", p, new Vector3(4.4f, 0f, 2.6f), 70f, highBack: true);
        }

        /// <summary>Mesa redonda de reuniones: tablero blanco y pie de dos tablas de madera en cruz.</summary>
        private static void RoundTable(Transform p, Vector3 basePos)
        {
            var root = Group("Mesa_Redonda", p, basePos, Quaternion.Euler(0f, 30f, 0f));
            Cylinder("Tablero", root, new Vector3(0f, 0.735f, 0f), new Vector3(0.95f, 0.015f, 0.95f), Pal.Canaleta);
            Cylinder("Canto", root, new Vector3(0f, 0.715f, 0f), new Vector3(0.96f, 0.008f, 0.96f), Pal.MesaTrabajo);
            Box("Pie_1", root, new Vector3(0f, 0.36f, 0f), new Vector3(0.62f, 0.72f, 0.03f), Pal.MesaTrabajo);
            Box("Pie_2", root, new Vector3(0f, 0.36f, 0f), new Vector3(0.03f, 0.72f, 0.62f), Pal.MesaTrabajo);
        }

        /// <summary>Mesa corrida pegada a una pared. <paramref name="inward"/> apunta de la pared hacia la sala.</summary>
        private static void DeskRun(string name, Transform p, Vector3 wallA, Vector3 wallB, Vector3 inward, Material top = null, float depth = DeskDepth)
        {
            float length = Vector3.Distance(wallA, wallB);
            var center = (wallA + wallB) * 0.5f + inward * (depth * 0.5f);
            Box($"{name}_Tablero", p, center + Vector3.up * (DeskHeight - 0.015f), new Vector3(depth, 0.03f, length), top ?? Pal.MesaTrabajo);
            Box($"{name}_Faldon", p, center - inward * (depth * 0.45f) + Vector3.up * (DeskHeight - 0.25f), new Vector3(0.02f, 0.4f, length), Pal.MetalGris);
            int panels = Mathf.Max(2, Mathf.RoundToInt(length / 1.6f) + 1);
            for (int i = 0; i < panels; i++)
            {
                float z = Mathf.Lerp(wallA.z + 0.02f, wallB.z - 0.02f, i / (float)(panels - 1));
                Box($"{name}_Pata_{i}", p, new Vector3(center.x, (DeskHeight - 0.03f) * 0.5f, z), new Vector3(depth - 0.06f, DeskHeight - 0.03f, 0.03f), Pal.MetalGris);
            }
        }

        private static void Workstation(string name, Transform p, Vector3 wallPoint, float yaw, bool screenOn, float chairOffset, float chairYaw,
            bool chair = true, string sticker = null)
        {
            var inward = Quaternion.Euler(0f, yaw, 0f) * Vector3.back; // Del monitor hacia la persona sentada.
            var monitorPos = wallPoint + inward * 0.3f + Vector3.up * DeskHeight;
            var root = Group(name, p, monitorPos, Quaternion.Euler(0f, yaw, 0f));

            Box("Monitor_Pie", root, new Vector3(0f, 0.008f, 0.02f), new Vector3(0.22f, 0.015f, 0.16f), Pal.PlasticoNegro);
            Box("Monitor_Cuello", root, new Vector3(0f, 0.13f, 0.05f), new Vector3(0.04f, 0.24f, 0.03f), Pal.PlasticoNegro);
            Box("Monitor_Marco", root, new Vector3(0f, 0.37f, 0.02f), new Vector3(0.56f, 0.34f, 0.03f), Pal.PlasticoNegro);
            Box("Monitor_Pantalla", root, new Vector3(0f, 0.37f, 0.002f), new Vector3(0.52f, 0.3f, 0.003f),
                screenOn ? Pal.PantallaEncendida : Pal.PantallaApagada, collider: false, isStatic: false);
            if (screenOn)
            {
                // Salvapantallas en reposo con la hora del instituto. Es la fuente de su propio resplandor.
                Text("Monitor_Reposo", root, new Vector3(0f, 0.37f, -0.001f), InstitutoClock.FrozenTimeText, new Vector2(0.18f, 0.07f), Hex("#7FA6C9"));
                PointLight("Monitor_Luz", root, new Vector3(0f, 0.35f, -0.25f), Hex("#9DB7D6"), 0.35f, 1.6f, LightShadows.None, LightmapBakeType.Realtime);
            }
            Box("Teclado", root, new Vector3(0f, 0.012f, -0.27f), new Vector3(0.44f, 0.02f, 0.15f), Pal.PlasticoNegro, collider: false);
            Box("Torre_PC", root, new Vector3(0.45f, 0.2f, 0.12f), new Vector3(0.18f, 0.4f, 0.4f), Pal.PlasticoNegro);
            if (sticker != null) // Pegatina de inventario en el frontal de la torre (como las del aula real).
            {
                Box("Pegatina", root, new Vector3(0.45f, 0.3f, -0.0815f), new Vector3(0.1f, 0.045f, 0.002f), Pal.Papel, collider: false);
                Text("Pegatina_Texto", root, new Vector3(0.45f, 0.3f, -0.083f), sticker, new Vector2(0.09f, 0.038f), Ink);
            }

            if (!chair) return;
            var chairPos = wallPoint + inward * (1.1f + chairOffset) + Quaternion.Euler(0f, yaw, 0f) * Vector3.right * (chairOffset * 0.5f);
            OfficeChair($"{name}_Silla", p, new Vector3(chairPos.x, 0f, chairPos.z), chairYaw, highBack: false); // Mirando a la mesa.
        }

        private static void Clutter(Transform p)
        {
            var folio = new Vector3(0.21f, 0.002f, 0.297f);
            float top = DeskHeight + 0.001f;
            Box("Folios_1", p, new Vector3(0.45f, top, 2.75f), folio, Pal.Papel, collider: false, isStatic: false).transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            Box("Folios_2", p, new Vector3(0.5f, top + 0.003f, 2.85f), folio, Pal.Papel, collider: false, isStatic: false).transform.localRotation = Quaternion.Euler(0f, -20f, 0f);
            Box("Folios_3", p, new Vector3(W - 0.45f, top, 7.35f), folio, Pal.Papel, collider: false, isStatic: false).transform.localRotation = Quaternion.Euler(0f, 70f, 0f);
            Box("Folios_4", p, new Vector3(0.4f, top, 8.6f), folio, Pal.Papel, collider: false, isStatic: false).transform.localRotation = Quaternion.Euler(0f, 4f, 0f);

            // Carpetas archivadoras de pie y una pila tumbada.
            Material[] binders = { Pal.PapeleraAzul, Pal.SillaNegra, Pal.PapeleraAmarilla, Pal.ChinchetaRoja, Pal.PapeleraAzul };
            for (int i = 0; i < binders.Length; i++)
                Box($"Archivador_{i}", p, new Vector3(0.12f, DeskHeight + 0.16f, 5.1f + i * 0.07f), new Vector3(0.24f, 0.32f, 0.06f), binders[i]);
            Box("Carpetas_Pila", p, new Vector3(W - 0.35f, DeskHeight + 0.04f, 8.4f), new Vector3(0.25f, 0.08f, 0.32f), Pal.PapeleraAzul)
                .transform.localRotation = Quaternion.Euler(0f, 15f, 0f);

            // Tazas de café: alguien no recogió antes de irse.
            foreach (var pos in new[] { new Vector3(0.6f, 0f, 3.3f), new Vector3(W - 0.55f, 0f, 9.7f), new Vector3(0.55f, 0f, 8.2f) })
                Cylinder($"Taza_{pos.z:0.0}", p, new Vector3(pos.x, DeskHeight + 0.05f, pos.z), new Vector3(0.08f, 0.05f, 0.08f), Pal.Canaleta);
        }

        private static void Lockers(string name, Transform p, Vector3 basePos, float yaw, int columns, int rows = 4,
            Vector2Int? signedLabel = null, string signature = null)
        {
            const float colWidth = 0.45f, height = 1.9f, depth = 0.5f;
            var root = Group(name, p, basePos, Quaternion.Euler(0f, yaw, 0f));
            float width = columns * colWidth, rowHeight = (height - 0.1f) / rows;
            // Frente hacia -Z local (hacia la sala).
            Box("Cuerpo", root, new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, depth), Pal.TaquillaMarco);
            for (int c = 0; c < columns; c++)
                for (int r = 0; r < rows; r++)
                {
                    float x = -width * 0.5f + colWidth * (c + 0.5f), y = 0.1f + rowHeight * (r + 0.5f);
                    Box($"Puerta_{c}{r}", root, new Vector3(x, y, -depth * 0.5f - 0.006f), new Vector3(colWidth - 0.04f, rowHeight - 0.04f, 0.01f), Pal.TaquillaAzul, collider: false);
                    Box($"Etiqueta_{c}{r}", root, new Vector3(x, y + rowHeight * 0.3f, -depth * 0.5f - 0.012f), new Vector3(0.08f, 0.03f, 0.003f), Pal.Papel, collider: false);
                    if (signedLabel == new Vector2Int(c, r)) // Una etiqueta con nombre entre todas las blancas.
                        Text($"Etiqueta_{c}{r}_Nombre", root, new Vector3(x, y + rowHeight * 0.3f, -depth * 0.5f - 0.0145f), signature,
                            new Vector2(0.072f, 0.022f), Ink);
                    Box($"Cerradura_{c}{r}", root, new Vector3(x + 0.14f, y, -depth * 0.5f - 0.012f), new Vector3(0.03f, 0.05f, 0.006f), Pal.MetalGris, collider: false);
                }
        }

        private static void WaterRack(Transform p, Vector3 basePos)
        {
            var root = Group("Garrafas_Agua", p, basePos, Quaternion.Euler(0f, 90f, 0f));
            foreach (float x in new[] { -0.45f, 0.45f })
                Box($"Estante_Lateral_{x:0.0}", root, new Vector3(x, 0.55f, 0f), new Vector3(0.03f, 1.1f, 0.4f), Pal.Canaleta);
            foreach (float y in new[] { 0.05f, 0.55f })
            {
                Box($"Estante_{y:0.00}", root, new Vector3(0f, y, 0f), new Vector3(0.9f, 0.02f, 0.4f), Pal.Canaleta);
                for (int i = 0; i < 3; i++)
                    Cylinder($"Garrafa_{y:0.00}_{i}", root, new Vector3(-0.3f + i * 0.3f, y + 0.23f, 0f), new Vector3(0.26f, 0.21f, 0.26f), Pal.Garrafa);
            }
            // Garrafas sueltas en el suelo, delante de la estantería (−Z local = hacia la sala).
            Cylinder("Garrafa_Suelo_1", root, new Vector3(-0.2f, 0.22f, -0.42f), new Vector3(0.26f, 0.21f, 0.26f), Pal.Garrafa);
            Cylinder("Garrafa_Suelo_2", root, new Vector3(0.12f, 0.22f, -0.48f), new Vector3(0.26f, 0.21f, 0.26f), Pal.Garrafa);
        }

        private static void NoticeBoard(Transform p)
        {
            // Plano de la pared del corcho: +X hacia la sala. Los carteles miran hacia +X (yaw -90: +Z local = -X).
            var board = Group("Tablon_Corcho", p, new Vector3(0.02f, 1.62f, 5.2f), Quaternion.Euler(0f, -90f, 0f)); // Sobre los ordenadores, pasado el pilar.
            Box("Corcho", board, Vector3.zero, new Vector3(3.6f, 1.0f, 0.02f), Pal.Corcho);
            Box("Marco_Sup", board, new Vector3(0f, 0.51f, -0.005f), new Vector3(3.64f, 0.03f, 0.03f), Pal.MesaTrabajo);
            Box("Marco_Inf", board, new Vector3(0f, -0.51f, -0.005f), new Vector3(3.64f, 0.03f, 0.03f), Pal.MesaTrabajo);

            Poster(board, "Cartel_Claustro", new Vector2(-1.2f, 0.12f), new Vector2(0.42f, 0.6f), -1.5f, Pal.Papel,
                "<b>CLAUSTRO</b>\n<size=70%>Reunión de evaluación\n2º trimestre</size>\n\n<size=60%>Jueves 14 de marzo\n16:30 · Sala de profesores</size>");
            Poster(board, "Cartel_Guardias", new Vector2(-0.6f, -0.05f), new Vector2(0.5f, 0.7f), 1f, Pal.Papel,
                "<b>GUARDIAS</b>\n<size=60%>1ª  Lunes ······ Aula 12\n2ª  Martes ····· Patio\n3ª  Miércoles · Biblioteca\n4ª  Jueves ····· <s>Recreo</s>\n5ª  Viernes ···· Aula 7</size>");
            Poster(board, "Cartel_Circular", new Vector2(0.05f, 0.15f), new Vector2(0.4f, 0.5f), -0.6f, Pal.Papel,
                $"<b>CIRCULAR {InstitutoClock.FrozenHour}/{InstitutoClock.FrozenMinute}</b>\n<size=60%>Se recuerda al profesorado que el timbre sonará a las 11:30.</size>");
            Poster(board, "Cartel_Tutorias", new Vector2(0.65f, -0.1f), new Vector2(0.42f, 0.55f), 2f, Pal.Papel,
                "<b>TUTORÍAS</b>\n<size=60%>Atención a familias\ncon cita previa</size>");
            Poster(board, "PostIt_1", new Vector2(1.1f, 0.3f), new Vector2(0.12f, 0.12f), 5f, Pal.PostIt, "<size=60%>fotocopias\n2ºB</size>");
            Poster(board, "PostIt_2", new Vector2(1.3f, 0.18f), new Vector2(0.12f, 0.12f), -4f, Pal.PostIt, "");
            Poster(board, "Cartel_Calendario", new Vector2(1.45f, -0.18f), new Vector2(0.45f, 0.5f), -1f, Pal.Papel,
                "<b>MARZO</b>\n<size=55%>L  M  X  <u>J</u>  V\n11 12 13 <u>14</u> 15</size>");
        }

        private static void Poster(Transform board, string name, Vector2 position, Vector2 size, float roll, Material material, string content)
        {
            var root = Group(name, board, new Vector3(position.x, position.y, -0.012f), Quaternion.Euler(0f, 0f, roll));
            Box("Papel", root, Vector3.zero, new Vector3(size.x, size.y, 0.002f), material, collider: false, isStatic: false);
            if (!string.IsNullOrEmpty(content))
                Text("Texto", root, new Vector3(0f, 0f, -0.002f), content, size * 0.86f, Ink, TextAlignmentOptions.Top);
        }

        // =====================================================================
        // Zona de juego: mesa de madera oscura y dos jugadores enfrentados a lo largo del aula.
        // =====================================================================

        private static void BuildGameZone(Transform p)
        {
            var table = Group("Mesa_De_Juego", p, TableCenter, Quaternion.identity);
            // Vieja mesa de reuniones reutilizada: tablero grueso, faldón y patas cuadradas. Larga en Z.
            Box("Tablero", table, new Vector3(0f, TableHeight - 0.022f, 0f), new Vector3(TableWidth, 0.045f, TableLength), Pal.MaderaOscura);
            // Reborde elevado que enmarca la zona de juego, y el centro algo más oscuro y gastado por el uso.
            const float rim = 0.07f, rimHeight = 0.04f;
            Box("Borde_Cerca", table, new Vector3(0f, TableHeight + rimHeight * 0.5f, -TableLength * 0.5f + rim * 0.5f), new Vector3(TableWidth, rimHeight, rim), Pal.MaderaOscura);
            Box("Borde_Lejos", table, new Vector3(0f, TableHeight + rimHeight * 0.5f, TableLength * 0.5f - rim * 0.5f), new Vector3(TableWidth, rimHeight, rim), Pal.MaderaOscura);
            Box("Borde_Izq", table, new Vector3(-TableWidth * 0.5f + rim * 0.5f, TableHeight + rimHeight * 0.5f, 0f), new Vector3(rim, rimHeight, TableLength - rim * 2f), Pal.MaderaOscura);
            Box("Borde_Der", table, new Vector3(TableWidth * 0.5f - rim * 0.5f, TableHeight + rimHeight * 0.5f, 0f), new Vector3(rim, rimHeight, TableLength - rim * 2f), Pal.MaderaOscura);
            Box("Superficie_Gastada", table, new Vector3(0f, TableHeight + 0.001f, 0f), new Vector3(TableWidth - rim * 2f, 0.002f, TableLength - rim * 2f), Pal.MaderaGastada, collider: false);
            Box("Faldon_Izq", table, new Vector3(-TableWidth * 0.5f + 0.06f, TableHeight - 0.1f, 0f), new Vector3(0.025f, 0.11f, TableLength - 0.2f), Pal.MaderaOscura);
            Box("Faldon_Der", table, new Vector3(TableWidth * 0.5f - 0.06f, TableHeight - 0.1f, 0f), new Vector3(0.025f, 0.11f, TableLength - 0.2f), Pal.MaderaOscura);
            Box("Faldon_Cerca", table, new Vector3(0f, TableHeight - 0.1f, -TableLength * 0.5f + 0.06f), new Vector3(TableWidth - 0.2f, 0.11f, 0.025f), Pal.MaderaOscura);
            Box("Faldon_Lejos", table, new Vector3(0f, TableHeight - 0.1f, TableLength * 0.5f - 0.06f), new Vector3(TableWidth - 0.2f, 0.11f, 0.025f), Pal.MaderaOscura);
            foreach (var c in new[] { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f) })
                Box("Pata", table, new Vector3(c.x * (TableWidth * 0.5f - 0.07f), (TableHeight - 0.045f) * 0.5f, c.y * (TableLength * 0.5f - 0.07f)),
                    new Vector3(0.07f, TableHeight - 0.045f, 0.07f), Pal.MaderaOscura);

            // Dos sillas de oficina: la del jugador 2 con respaldo alto, para distinguir los lados en plano general.
            var p1 = TableCenter + new Vector3(0f, 0f, -TableLength * 0.5f - 0.48f);
            var p2 = TableCenter + new Vector3(0f, 0f, TableLength * 0.5f + 0.48f);
            OfficeChair("Silla_Jugador1", p, p1, 0f, highBack: false);
            var rivalSwivel = OfficeChair("Silla_Jugador2", p, p2, 180f, highBack: true);
            SeatedFigure("Jugador1_Placeholder", p, p1, 0f);
            PlaceTeacher(rivalSwivel);
        }

        // --- El rival: el profesor, sentado como "mente maestra" (pose y cabeza separada exportadas desde Blender) ---
        private const string TeacherModelPath = "Assets/SemestreFinal/Art/Characters/Raul/Raul_Sentado.fbx";
        private const string TeacherFacePath = "Assets/SemestreFinal/Art/Characters/Raul/T_Raul_Cara.jpg";
        private const float TeacherYaw = 180f; // Orientación del FBX para que mire al jugador (−Z en el aula).

        /// <summary>
        /// Sienta al profesor en la parte giratoria de la silla del rival: la silla empieza de espaldas (mirando a la
        /// ventana) y gira hacia el jugador cuando este se acerca (<see cref="SemestreFinal.Gameplay.ChairSpin"/>).
        /// </summary>
        private static void PlaceTeacher(Transform swivel)
        {
            if (RaulMixamoSetup.Available)
            {
                PlaceAnimatedTeacher(swivel);
                return;
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(TeacherModelPath);
            if (model == null)
            {
                Debug.LogWarning($"[Instituto] No se encuentra {TeacherModelPath}: la silla del rival queda vacía.");
                return;
            }
            var teacher = (GameObject)PrefabUtility.InstantiatePrefab(model);
            teacher.name = "Rival_Profesor";
            // La silla ya mira al jugador (yaw 180 en el aula): el modelo va alineado con ella, encima del asiento.
            teacher.transform.SetParent(swivel, false);
            teacher.transform.localPosition = Vector3.zero;
            teacher.transform.rotation = Quaternion.Euler(0f, TeacherYaw, 0f);
            ApplyTeacherMaterials(teacher);

            var head = teacher.transform.Find("Raul_Cuerpo/Raul_Cabeza") ?? FindDeep(teacher.transform, "Raul_Cabeza");
            SemestreFinal.Gameplay.HeadTracker tracker = null;
            if (head != null) tracker = head.gameObject.AddComponent<SemestreFinal.Gameplay.HeadTracker>();
            else Debug.LogWarning("[Instituto] El modelo del profesor no tiene 'Raul_Cabeza': la cabeza no seguirá al jugador.");

            var spin = swivel.gameObject.AddComponent<SemestreFinal.Gameplay.ChairSpin>();
            if (tracker != null) SetRef(spin, "headTracker", tracker);
        }

        /// <summary>
        /// Raúl de Mixamo (Humanoid): reposo de espaldas → la silla gira → aplauso lento → se inclina al sentarse
        /// el jugador. La mirada es el IK de Unity (<see cref="SemestreFinal.Gameplay.AnimatorLookAt"/>).
        /// </summary>
        private static void PlaceAnimatedTeacher(Transform swivel)
        {
            var controller = RaulMixamoSetup.Setup();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(RaulMixamoSetup.ModelPath);
            var teacher = (GameObject)PrefabUtility.InstantiatePrefab(model);
            teacher.name = "Rival_Profesor";
            teacher.transform.SetParent(swivel, false);
            teacher.transform.localPosition = Vector3.zero;
            teacher.transform.localRotation = Quaternion.Euler(0f, MixamoYaw, 0f);
            ApplyTeacherMaterials(teacher);

            var animator = teacher.GetComponent<Animator>() ?? teacher.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Pose sentada ya en el editor (sin esto se vería en pose de reposo de Mixamo hasta pulsar Play).
            var idle = AssetDatabase.LoadAllAssetsAtPath("Assets/SemestreFinal/Art/Characters/Raul/Mixamo/Raul_Reposo.fbx")
                .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            if (idle != null) idle.SampleAnimation(teacher, 0f);

            // Palmadas: eventos "Palmada" del clip de aplauso → ClapSound (sonido 3D desde la silla).
            var clapSource = teacher.AddComponent<AudioSource>();
            clapSource.playOnAwake = false;
            clapSource.spatialBlend = 1f;
            clapSource.minDistance = 1.5f;
            clapSource.maxDistance = 18f;
            var clap = teacher.AddComponent<SemestreFinal.Audio.ClapSound>();
            // Palmadas grabadas (Art/Audio/Aplauso); si no están, ClapSound usa las procedurales.
            var clapClips = AssetDatabase.FindAssets("t:AudioClip Palmada_", new[] { "Assets/SemestreFinal/Art/Audio/Aplauso" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToList();
            SetRefArray(clap, "clips", clapClips);
            Debug.Log($"[Instituto] Aplauso: {clapClips.Count} palmadas grabadas.");

            var look = teacher.AddComponent<SemestreFinal.Gameplay.AnimatorLookAt>();
            var spin = swivel.gameObject.AddComponent<SemestreFinal.Gameplay.ChairSpin>();
            SetRef(spin, "headTracker", look);
            // Gira a los 5 s de empezar la intro, aún de frente a él (tras el aplauso de espaldas).
            SetFloat(spin, "spinAtSeconds", 5f);
            // De espaldas, girado solo 30° hacia la derecha.
            SetFloat(spin, "startAngle", TeacherBackAngle);
            var sequence = teacher.AddComponent<SemestreFinal.Gameplay.TeacherSequence>();
            SetRef(sequence, "chair", spin);
            SetRef(sequence, "animator", animator);
        }

        private const string TeacherShirtPath = "Assets/SemestreFinal/Art/Characters/Raul/T_Raul_Camiseta.png";
        private const float TeacherBackAngle = -150f; // 180 = de espaldas del todo.
        private const float MixamoYaw = 0f; // Mixamo mira hacia +Z local: con la silla (yaw 180) queda de cara al jugador.

        /// <summary>
        /// Materiales de la paleta según el nombre que traen del FBX (colores planos, estilo PS1). Los que no están en la
        /// lista y traen su propia textura (p. ej. el estampado de la camiseta) se conservan.
        /// </summary>
        private static void ApplyTeacherMaterials(GameObject teacher)
        {
            var face = Pal.Textured("M_Raul_Cara", AssetDatabase.LoadAssetAtPath<Texture2D>(TeacherFacePath), 0.25f);
            var byName = new System.Collections.Generic.Dictionary<string, Material>
            {
                { "VersionFinalRaul", face },
                { "Ropa_Camiseta", Pal.Lit("M_Raul_Camiseta", "#1D1D21", 0.1f) },
                { "Ropa_Vaqueros", Pal.Lit("M_Raul_Vaqueros", "#3E5A7C", 0.15f) },
                { "Ropa_Zapatillas", Pal.Lit("M_Raul_Zapatillas", "#161618", 0.35f) },
                { "Ropa_Suela", Pal.Lit("M_Raul_Suela", "#5C5C5A", 0.3f) },
                { "Piel_Cuerpo", Pal.Lit("M_Raul_Piel", "#C49C85", 0.35f) },
                { "Ropa_Munequera", Pal.Lit("M_Raul_Munequera", "#0E0E10", 0.4f) },
            };
            // El estampado de la camiseta (diseño del equipo): Mixamo no lo incluye en el FBX.
            var print = AssetDatabase.LoadAssetAtPath<Texture2D>(TeacherShirtPath);
            if (print != null) byName["Marca Camiseta"] = Pal.Textured("M_Raul_CamisetaEstampado", print, 0.1f);
            foreach (var renderer in teacher.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    string key = materials[i] != null ? materials[i].name.Replace(" (Instance)", "") : "";
                    if (byName.TryGetValue(key, out var m)) materials[i] = m;
                    else if (materials[i] == null || !materials[i].HasProperty("_BaseMap") || materials[i].GetTexture("_BaseMap") == null)
                        materials[i] = byName["Ropa_Camiseta"];
                    Debug.Log($"[Instituto] Raúl: material '{key}' -> {materials[i].name}");
                }
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        /// <summary>Silla de oficina de las fotos: base de estrella, pistón, asiento y respaldo. El asiento mira hacia +Z local.</summary>
        /// <returns>La parte giratoria (asiento, respaldo y brazos), que gira sobre el pistón.</returns>
        private static Transform OfficeChair(string name, Transform p, Vector3 position, float yaw, bool highBack)
        {
            var root = Group(name, p, position, Quaternion.Euler(0f, yaw, 0f));
            var swivel = Group("Giratorio", root, Vector3.zero, Quaternion.identity);
            for (int i = 0; i < 5; i++)
            {
                var rot = Quaternion.Euler(0f, i * 72f, 0f);
                var leg = Box($"Base_{i}", root, rot * new Vector3(0f, 0.06f, 0.15f), new Vector3(0.04f, 0.035f, 0.3f), Pal.PlasticoNegro, collider: false, isStatic: false);
                leg.transform.localRotation = rot;
                Box($"Rueda_{i}", root, rot * new Vector3(0f, 0.03f, 0.3f), new Vector3(0.045f, 0.05f, 0.05f), Pal.PlasticoNegro, collider: false, isStatic: false);
            }
            Cylinder("Piston", root, new Vector3(0f, 0.27f, 0f), new Vector3(0.05f, 0.2f, 0.05f), Pal.MetalGris, isStatic: false);
            Box("Asiento", swivel, new Vector3(0f, 0.5f, 0f), new Vector3(0.48f, 0.08f, 0.46f), Pal.SillaNegra, isStatic: false);
            float backH = highBack ? 0.68f : 0.5f;
            Box("Respaldo", swivel, new Vector3(0f, 0.6f + backH * 0.5f, -0.25f), new Vector3(0.46f, backH, 0.06f), Pal.SillaNegra, isStatic: false)
                .transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            foreach (float x in new[] { -0.27f, 0.27f })
            {
                Box($"Brazo_{x:0.00}", swivel, new Vector3(x, 0.71f, -0.02f), new Vector3(0.05f, 0.03f, 0.3f), Pal.PlasticoNegro, isStatic: false);
                Box($"Brazo_Soporte_{x:0.00}", swivel, new Vector3(x, 0.6f, -0.08f), new Vector3(0.03f, 0.2f, 0.04f), Pal.PlasticoNegro, isStatic: false);
            }
            return swivel;
        }

        /// <summary>Maniquí neutro sentado (marcador de posición del jugador, no es un personaje).</summary>
        private static void SeatedFigure(string name, Transform p, Vector3 chairPos, float yaw)
        {
            var root = Group(name, p, chairPos, Quaternion.Euler(0f, yaw, 0f));
            var m = Pal.Maniqui;
            Box("Cadera", root, new Vector3(0f, 0.62f, -0.04f), new Vector3(0.36f, 0.16f, 0.28f), m, collider: false, isStatic: false);
            Box("Torso", root, new Vector3(0f, 0.97f, -0.03f), new Vector3(0.4f, 0.55f, 0.24f), m, collider: false, isStatic: false)
                .transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            Box("Cuello", root, new Vector3(0f, 1.27f, 0.02f), new Vector3(0.1f, 0.1f, 0.1f), m, collider: false, isStatic: false);
            Sphere("Cabeza", root, new Vector3(0f, 1.36f, 0.04f), 0.22f, m);
            foreach (float x in new[] { -0.1f, 0.1f })
            {
                Box($"Muslo_{x:0.0}", root, new Vector3(x, 0.6f, 0.18f), new Vector3(0.15f, 0.14f, 0.44f), m, collider: false, isStatic: false);
                Box($"Pierna_{x:0.0}", root, new Vector3(x, 0.3f, 0.38f), new Vector3(0.12f, 0.5f, 0.12f), m, collider: false, isStatic: false);
            }
            foreach (float x in new[] { -0.25f, 0.25f })
            {
                Box($"Brazo_{x:0.00}", root, new Vector3(x, 1.02f, 0.04f), new Vector3(0.1f, 0.32f, 0.1f), m, collider: false, isStatic: false)
                    .transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
                // Antebrazos apoyados en el borde de la mesa.
                Box($"Antebrazo_{x:0.00}", root, new Vector3(x * 0.85f, TableHeight + 0.05f, 0.32f), new Vector3(0.09f, 0.09f, 0.32f), m, collider: false, isStatic: false);
            }
        }

        private static void Sphere(string name, Transform parent, Vector3 localPosition, float diameter, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = Vector3.one * diameter;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        // =====================================================================
        // Iluminación: la fila de regletas de las fotos. Solo la de la mesa va a pleno rendimiento;
        // el fondo queda oscuro para que la ventana y la farola se lean.
        // =====================================================================

        private static void BuildLights(Transform p)
        {
            Fluorescent("F1_Puerta_Normal", p, new Vector3(LampX, LampY, 1.6f), FluorescentFlicker.Mode.Steady, 111, 1.0f, LightShadows.None);
            Fluorescent("F2_Taquillas_Irregular", p, new Vector3(LampX, LampY, 3.9f), FluorescentFlicker.Mode.Burst, 222, 1.1f, LightShadows.None);
            Fluorescent("F3_Mesa_Principal", p, new Vector3(LampX - 0.3f, LampY, TableCenter.z), FluorescentFlicker.Mode.Steady, 333, 2.6f, LightShadows.Soft);
            Fluorescent("F4_Centro_ParpadeoLento", p, new Vector3(LampX, LampY, 6.0f), FluorescentFlicker.Mode.SlowDip, 444, 1.1f, LightShadows.Soft);
            Fluorescent("F5_Fondo_Apagado", p, new Vector3(LampX, LampY, 10.3f), FluorescentFlicker.Mode.Dead, 555, 1.2f, LightShadows.None);

            PointLight("Senal_Salida_Luz", p, new Vector3(W - 0.3f, 2.2f, DoorMidZ), Hex("#3BD16F"), 0.45f, 2.2f, LightShadows.None, LightmapBakeType.Mixed);
            PointLight("LuzEmergencia_Luz", p, new Vector3(W - 0.3f, 2.2f, DoorZ1 + 0.4f), Hex("#EDEDE6"), 0.3f, 2.5f, LightShadows.None, LightmapBakeType.Baked);
        }

        // =====================================================================
        // Exterior nocturno, cotidiano: acera, calzada, farola, árboles y el edificio de enfrente.
        // =====================================================================

        private static void BuildExterior(Transform p)
        {
            const float street = -0.3f; // La acera queda un poco por debajo del suelo del aula.
            Box("Calzada", p, new Vector3(W + 8f, street - 0.1f, L * 0.5f), new Vector3(30f, 0.1f, 50f), Pal.Asfalto, collider: false);
            Box("Acera_Lateral", p, new Vector3(W + 1.3f, street, L * 0.5f), new Vector3(2.5f, 0.1f, 50f), Pal.Acera, collider: false);
            Box("Bordillo_Lateral", p, new Vector3(W + 2.6f, street, L * 0.5f), new Vector3(0.15f, 0.12f, 50f), Pal.Bordillo, collider: false);
            Box("Acera_Fondo", p, new Vector3(W * 0.5f - 2f, street, L + 1.3f), new Vector3(W + 6f, 0.1f, 2.5f), Pal.Acera, collider: false);
            Box("Muro_Fondo", p, new Vector3(W * 0.5f - 2f, street + 0.35f, L + 2.7f), new Vector3(W + 6f, 0.6f, 0.25f), Pal.Bordillo, collider: false);
            Box("Acera_Enfrente", p, new Vector3(W + 11f, street, L * 0.5f), new Vector3(2.5f, 0.1f, 50f), Pal.Acera, collider: false);

            // Edificios: casi todas las ventanas a oscuras y alguna encendida (su propia fuente).
            // Desde la mesa, por las ventanas se ve sobre todo a la altura de los ojos: fachadas, no suelo.
            Facade("Edificio_Enfrente", p, new Vector3(W + 12.5f, street, L * 0.5f), Vector3.left, 50f, new Vector2Int(1, 6));
            Facade("Edificio_Fondo", p, new Vector3(W * 0.5f, street, L + 9f), Vector3.back, 30f, new Vector2Int(0, 6), new Vector2Int(1, 4));
            Box("Acera_Edificio_Fondo", p, new Vector3(W * 0.5f, street, L + 7.6f), new Vector3(30f, 0.1f, 2.4f), Pal.Acera, collider: false);

            // Farolas: las únicas luces del exterior. Una frente al ventanal y otra detrás de la ventana del fondo,
            // para que el jugador 2 tenga la calle iluminada a su espalda (plano C).
            Streetlight("Farola_Calle", p, new Vector3(W + 2.2f, street, 7.4f), 0f, shadows: true);
            Streetlight("Farola_Fondo", p, new Vector3(0.6f, street, L + 2.2f), 90f, shadows: false);
            Streetlight("Farola_Enfrente", p, new Vector3(W + 10.6f, street, 3.5f), 180f, shadows: false);
            Streetlight("Farola_Edificio_Fondo", p, new Vector3(4.2f, street, L + 7.2f), -90f, shadows: false);

            Tree("Arbol_Fondo", p, new Vector3(3.0f, street, L + 1.9f), 0.9f);
            Tree("Arbol_Calle", p, new Vector3(W + 1.5f, street, 2.2f), 0.9f);
            Tree("Arbol_Enfrente", p, new Vector3(W + 11f, street, 12f), 1.2f);
        }

        /// <summary>
        /// Fachada de tres plantas con ventanas. <paramref name="front"/> = hacia dónde mira (hacia el aula).
        /// <paramref name="lit"/>: (planta, columna) de las ventanas encendidas.
        /// </summary>
        private static void Facade(string name, Transform p, Vector3 baseCenter, Vector3 front, float length, params Vector2Int[] lit)
        {
            var root = Group(name, p, baseCenter, Quaternion.LookRotation(-front, Vector3.up)); // +Z local hacia dentro del edificio.
            Box("Muro", root, new Vector3(0f, 4.8f, 0.25f), new Vector3(length, 9.6f, 0.5f), Pal.Fachada, collider: false);
            int columns = Mathf.FloorToInt(length / 3f);
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < columns; col++)
                {
                    bool on = System.Array.IndexOf(lit, new Vector2Int(row, col)) >= 0;
                    Box($"Ventana_{row}_{col}", root, new Vector3(-length * 0.5f + 1.5f + col * 3f, 1.6f + row * 3f, -0.01f),
                        new Vector3(1.1f, 1.3f, 0.02f), on ? Pal.VentanaVecinoLuz : Pal.VentanaOscura, collider: false, isStatic: !on);
                }
        }

        /// <summary>Farola de brazo: poste, luminaria emisiva y su luz. El brazo apunta hacia +X local.</summary>
        private static void Streetlight(string name, Transform p, Vector3 position, float yaw, bool shadows)
        {
            var lamp = Group(name, p, position, Quaternion.Euler(0f, yaw, 0f));
            Cylinder("Poste", lamp, new Vector3(0f, 2.4f, 0f), new Vector3(0.1f, 2.4f, 0.1f), Pal.VentanaMarco);
            Box("Brazo", lamp, new Vector3(0.4f, 4.75f, 0f), new Vector3(0.85f, 0.06f, 0.06f), Pal.VentanaMarco, collider: false);
            Box("Luminaria", lamp, new Vector3(0.8f, 4.7f, 0f), new Vector3(0.5f, 0.12f, 0.26f), Pal.FarolaLuz, collider: false, isStatic: false);
            var spot = new GameObject("Luz").AddComponent<Light>();
            spot.transform.SetParent(lamp, false);
            spot.transform.localPosition = new Vector3(0.8f, 4.6f, 0f);
            spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            spot.type = LightType.Spot;
            spot.color = Hex("#E9B87A");
            spot.intensity = 45f; // A ~5 m del suelo: hace falta bastante intensidad para que la acera se lea desde dentro.
            spot.range = 16f;
            spot.spotAngle = 100f;
            spot.innerSpotAngle = 45f;
            spot.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        private static void Tree(string name, Transform p, Vector3 position, float scale)
        {
            var root = Group(name, p, position, Quaternion.identity);
            root.localScale = Vector3.one * scale;
            Cylinder("Tronco", root, new Vector3(0f, 1.2f, 0f), new Vector3(0.22f, 1.2f, 0.22f), Pal.Tronco);
            Sphere("Copa_1", root, new Vector3(0f, 3.1f, 0f), 2.2f, Pal.Hojas);
            Sphere("Copa_2", root, new Vector3(0.6f, 2.7f, 0.3f), 1.5f, Pal.Hojas);
            Sphere("Copa_3", root, new Vector3(-0.5f, 2.8f, -0.4f), 1.6f, Pal.Hojas);
        }

        // =====================================================================
        // Encuadres de referencia (cámaras desactivadas, sin lógica): A–E del documento.
        // =====================================================================

        private static void BuildCameraMarkers(Transform p)
        {
            var t = TableCenter;
            Marker(p, "A_Plano_General", t + new Vector3(0.15f, 2.1f, -3.7f), t + new Vector3(0f, 0.6f, 1.9f), 58f);
            float seat = TableLength * 0.5f + 0.48f; // Distancia del centro de la mesa a cada silla.
            Marker(p, "B_Jugador1", new Vector3(3.45f, 1.62f, t.z + seat + 0.95f), t + new Vector3(0f, 1.05f, -seat), 42f);
            Marker(p, "C_Jugador2", new Vector3(1.7f, 1.66f, t.z - seat - 0.95f), t + new Vector3(0f, 1.05f, seat), 42f);
            Marker(p, "D_Mesa", SeatedEye, t + new Vector3(0f, TableHeight, 0.15f), 60f);
            Marker(p, "E_Tension", new Vector3(2.8f, 0.98f, t.z - 0.75f), t + new Vector3(0f, 1.3f, seat), 38f);
        }

        /// <summary>Ojos del jugador 1 sentado: la pose del plano D y el final de la escena de llegada.</summary>
        private static Vector3 SeatedEye => new Vector3(TableCenter.x, 1.42f, TableCenter.z - TableLength * 0.5f - 0.48f + 0.1f);

        private static Camera Marker(Transform p, string name, Vector3 position, Vector3 lookAt, float fov)
        {
            var go = new GameObject(name, typeof(Camera));
            go.transform.SetParent(p, false);
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position, Vector3.up));
            var camera = go.GetComponent<Camera>();
            camera.fieldOfView = fov;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = NightSky;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camera.enabled = false;
            return camera;
        }

        // =====================================================================
        // Escena de llegada: entrar por la puerta, caminar hasta la silla, apartarla y sentarse.
        // Termina exactamente en el plano D. Es la cámara activa al pulsar Play.
        // =====================================================================

        private static void BuildIntro(Transform p)
        {
            var t = TableCenter;
            var chair = GameObject.Find("Silla_Jugador1").transform;
            var tableLook = t + new Vector3(0f, TableHeight, 0.15f);

            // Empieza en el umbral de la puerta A (pared derecha), ya mirando hacia el fondo del aula.
            var camera = Marker(p, "Camara_Jugador1_Intro", new Vector3(W - 0.55f, 1.65f, DoorMidZ + 0.1f), t + new Vector3(0.3f, 1.3f, 0f), 60f);
            camera.enabled = true;
            camera.gameObject.tag = "MainCamera";
            camera.gameObject.AddComponent<AudioListener>();

            var route = Group("Recorrido", p, Vector3.zero, Quaternion.identity);
            Transform MakePose(string name, Vector3 position, Vector3 lookAt)
            {
                var pose = new GameObject(name).transform;
                pose.SetParent(route, false);
                pose.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position, Vector3.up));
                return pose;
            }

            var chairPos = chair.position;
            var seated = SeatedEye;
            // (pose, duración, caminando). El primero es el inicio; el último, sentado = plano D.
            var steps = new (Transform pose, float duration, bool walking)[]
            {
                (MakePose("0_Puerta", camera.transform.position, t + new Vector3(0.3f, 1.3f, 0f)), 0f, false),
                // Paso lento: el profesor aplaude de espaldas mientras el jugador se acerca.
                (MakePose("1_Pasillo", new Vector3(3.65f, 1.66f, chairPos.z - 4.2f), t + new Vector3(0.2f, 1.2f, 0f)), 3.4f, true),
                (MakePose("2_Cerca", new Vector3(3.3f, 1.65f, chairPos.z - 1.7f), t + new Vector3(0.1f, 1.0f, 0f)), 3.0f, true),
                // Junto a la silla: deja de aplaudir y su silla gira (ChairSpin, paso 3).
                (MakePose("3_Junto_Silla", new Vector3(3.05f, 1.63f, chairPos.z - 0.75f), chairPos + new Vector3(0f, 0.55f, 0f)), 2.0f, true),
                (MakePose("4_Aparta_Silla", new Vector3(3.0f, 1.6f, chairPos.z - 0.72f), chairPos + new Vector3(0f, 0.45f, -0.25f)), 1.2f, false),
                // Rodea la silla apartada por su lado y entra en el hueco entre la silla y la mesa:
                // así se sienta hacia abajo (la silla se acerca por debajo) en vez de atravesar el respaldo.
                (MakePose("5_Junto_Mesa", new Vector3(3.08f, 1.63f, seated.z - 0.05f), tableLook + new Vector3(0.25f, 0f, 0f)), 0.9f, true),
                (MakePose("6_Delante_Silla", new Vector3(t.x, 1.62f, seated.z - 0.03f), tableLook), 0.6f, false),
                (MakePose("7_Sentado", seated, tableLook), 1.3f, false),
            };

            var intro = camera.gameObject.AddComponent<SemestreFinal.Gameplay.SeatIntro>();
            var so = new SerializedObject(intro);
            var array = so.FindProperty("steps");
            array.arraySize = steps.Length;
            for (int i = 0; i < steps.Length; i++)
            {
                var element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("pose").objectReferenceValue = steps[i].pose;
                element.FindPropertyRelative("duration").floatValue = steps[i].duration;
                element.FindPropertyRelative("walking").boolValue = steps[i].walking;
            }
            so.FindProperty("chair").objectReferenceValue = chair;
            so.FindProperty("pullChairAtStep").intValue = 4;
            var hide = so.FindProperty("hideWhilePlaying");
            hide.arraySize = 1;
            hide.GetArrayElementAtIndex(0).objectReferenceValue = GameObject.Find("Jugador1_Placeholder");
            so.ApplyModifiedPropertiesWithoutUndo();

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenePath) != null)
            {
                // Proyecto del juego del equipo: al sentarse, pasa a su escena de partida.
                var next = camera.gameObject.AddComponent<SemestreFinal.Gameplay.ContinueAfterIntro>();
                SetRef(next, "intro", intro);
                var nso = new SerializedObject(next);
                nso.FindProperty("nextScene").stringValue = Path.GetFileNameWithoutExtension(GameScenePath);
                nso.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log($"[Instituto] Al sentarse, la llegada continúa en {GameScenePath}.");
            }
            else
            {
                // Sin escena de partida aparte: la misma cámara pasa a ser la de juego (mirar alrededor con límites).
                var look = camera.gameObject.AddComponent<SemestreFinal.Gameplay.SeatedLook>();
                SetRef(look, "intro", intro);
            }

            // El profesor sigue con la cabeza a esta cámara (el jugador) mientras entra y se sienta.
            var tracker = Object.FindAnyObjectByType<SemestreFinal.Gameplay.HeadTracker>();
            if (tracker != null) SetRef(tracker, "target", camera.transform);
            // La silla del profesor gira cuando el jugador empieza a acercarse a la mesa (paso 2 del recorrido).
            var spin = Object.FindAnyObjectByType<SemestreFinal.Gameplay.ChairSpin>();
            if (spin != null) SetRef(spin, "intro", intro);
            var animatedLook = Object.FindAnyObjectByType<SemestreFinal.Gameplay.AnimatorLookAt>();
            if (animatedLook != null) SetRef(animatedLook, "target", camera.transform);
            var sequence = Object.FindAnyObjectByType<SemestreFinal.Gameplay.TeacherSequence>();
            if (sequence != null) SetRef(sequence, "intro", intro);
        }

        private static void BuildVolume()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                Debug.LogWarning("[Instituto] Falta VP_Instituto_Base: genera antes el menú (Build Main Menu Scene).");
                return;
            }
            var volume = new GameObject("Volume_Global_Instituto").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // =====================================================================
        // Renders de los encuadres (para la propuesta visual).
        // Uso: Unity.exe -batchmode -projectPath ... -executeMethod SemestreFinal.Editor.AulaProfesoresBuilder.BuildAndRender -quit
        // =====================================================================

        public static void BuildAndRender()
        {
            Build();
            RenderShots();
        }

        [MenuItem("Semestre Final/Render Aula Profesores (encuadres)")]
        public static void RenderShots()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var cameras = GameObject.Find("Camaras_Propuesta").GetComponentsInChildren<Camera>(true);
            Directory.CreateDirectory("Captures");

            // Pasada de calentamiento: el primer render puede salir antes de que los shaders y texturas estén listos.
            var warm = new RenderTexture(640, 360, 24);
            foreach (var camera in cameras)
            {
                camera.targetTexture = warm;
                camera.Render();
                camera.targetTexture = null;
            }
            warm.Release();

            foreach (var camera in cameras)
                RenderToPng(camera, $"aula_{camera.name}");

            // Cada punto de paso de la escena de llegada, con la cámara del jugador (sin balanceo).
            var introCamera = GameObject.Find("Camara_Jugador1_Intro")?.GetComponent<Camera>();
            var route = GameObject.Find("Recorrido");
            if (introCamera == null || route == null) return;
            var original = new Pose(introCamera.transform.position, introCamera.transform.rotation);
            var body = GameObject.Find("Jugador1_Placeholder"); // En Play lo oculta SeatIntro: aquí igual.
            if (body != null) body.SetActive(false);
            foreach (Transform pose in route.transform)
            {
                introCamera.transform.SetPositionAndRotation(pose.position, pose.rotation);
                RenderToPng(introCamera, $"intro_{pose.name}");
            }
            if (body != null) body.SetActive(true);
            introCamera.transform.SetPositionAndRotation(original.position, original.rotation);
        }

        private static void RenderToPng(Camera camera, string name)
        {
            var rt = new RenderTexture(1920, 1080, 24);
            bool wasEnabled = camera.enabled;
            camera.targetTexture = rt;
            camera.enabled = true;
            camera.Render();
            camera.enabled = wasEnabled;
            camera.targetTexture = null;

            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            string path = Path.GetFullPath($"Captures/{name}.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Debug.Log($"[Instituto] Render: {path}");
        }
    }
}
