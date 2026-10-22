// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using System;
using System.IO;
using System.Linq;
using SemestreFinal.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SemestreFinal.Editor
{
    /// <summary>
    /// Pasos de preparación pensados para línea de comandos (-batchmode -executeMethod), sin diálogos.
    /// Uso: Unity.exe -batchmode -projectPath ... -executeMethod SemestreFinal.Editor.InstitutoBatch.Setup -quit
    /// </summary>
    public static class InstitutoBatch
    {
        private const string TmpPackage = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        private const string ScenePath = "Assets/SemestreFinal/Scenes/MainMenu.unity";

        /// <summary>Importa TMP Essential Resources (si faltan) y configura SSAO + Decal en los Universal Renderers de PC.</summary>
        public static void Setup()
        {
            if (!Directory.Exists("Assets/TextMesh Pro"))
            {
                AssetDatabase.ImportPackage(Path.GetFullPath(TmpPackage), false);
                Debug.Log("[Instituto] TMP Essential Resources importado.");
            }
            ConfigureRendererFeatures();
        }

        /// <summary>Render Settings + generación de la escena. Ejecutar después de <see cref="Setup"/> (en otra pasada).</summary>
        public static void BuildAll()
        {
            InstitutoRenderSetup.Apply();
            MainMenuSceneBuilder.Build();
        }

        [MenuItem("Semestre Final/Configure SSAO + Decal (PC_Renderer)")]
        public static void ConfigureRendererFeatures()
        {
            var ssaoType = FeatureType("ScreenSpaceAmbientOcclusion");
            var decalType = typeof(DecalRendererFeature);

            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets/Settings" }))
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null || !data.name.StartsWith("PC_")) continue; // Mobile_Renderer se deja como está.

                var ssao = data.rendererFeatures.FirstOrDefault(f => f != null && f.GetType() == ssaoType) ?? AddFeature(data, ssaoType, "ScreenSpaceAmbientOcclusion");
                var so = new SerializedObject(ssao);
                so.FindProperty("m_Settings.Intensity").floatValue = 1.2f;
                so.FindProperty("m_Settings.Radius").floatValue = 0.35f;
                so.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.35f;
                so.FindProperty("m_Settings.Samples").enumValueIndex = 1; // Medium
                so.FindProperty("m_Settings.Downsample").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();

                if (!data.rendererFeatures.Any(f => f != null && f.GetType() == decalType))
                    AddFeature(data, decalType, "Decal");

                EditorUtility.SetDirty(data);
                Debug.Log($"[Instituto] '{data.name}': SSAO configurado y Decal presente.");
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Lo mismo que hace el botón "Add Renderer Feature" del Inspector.</summary>
        private static ScriptableRendererFeature AddFeature(ScriptableRendererData data, Type type, string name)
        {
            var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
            feature.name = name;
            AssetDatabase.AddObjectToAsset(feature, data);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

            var so = new SerializedObject(data);
            var features = so.FindProperty("m_RendererFeatures");
            var map = so.FindProperty("m_RendererFeatureMap");
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            so.ApplyModifiedPropertiesWithoutUndo();
            data.SetDirty();
            return feature;
        }

        private static Type FeatureType(string name) =>
            TypeCache.GetTypesDerivedFrom<ScriptableRendererFeature>().First(t => t.Name == name);

        // =====================================================================
        // Capturas: entra en Play, espera, fotografía la cámara del jugador y sale.
        // Uso: Unity.exe -batchmode -projectPath ... -executeMethod SemestreFinal.Editor.InstitutoBatch.Capture
        //      (sin -quit ni -nographics). Opcional: -captureTag <prefijo> para nombrar los PNG en Captures/.
        // =====================================================================

        private const string CaptureKey = "SemestreFinal.Capture";
        private const string CaptureTagKey = "SemestreFinal.CaptureTag";

        public static void Capture()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-captureTag");
            SessionState.SetString(CaptureTagKey, i >= 0 && i + 1 < args.Length ? args[i + 1] : "captura");
            SessionState.SetBool(CaptureKey, true);

            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void ResumeCapture()
        {
            if (!SessionState.GetBool(CaptureKey, false)) return;
            EditorApplication.update += CaptureStep;
        }

        private static double startTime = -1, stepTime;
        private static int step, stepFrame;

        private static void CaptureStep()
        {
            if (!EditorApplication.isPlaying) return;
            double now = EditorApplication.timeSinceStartup;
            if (startTime < 0) startTime = stepTime = now;

            var controller = UnityEngine.Object.FindAnyObjectByType<MenuController>();
            var rig = UnityEngine.Object.FindAnyObjectByType<MenuCameraRig>();
            string tag = SessionState.GetString(CaptureTagKey, "captura");

            // Se espera a que la cámara termine de moverse y a unos fotogramas más (no a un tiempo fijo):
            // al cargar, la compilación de shaders puede frenar los primeros fotogramas.
            bool settled = rig != null && !rig.IsBlending && Time.frameCount - stepFrame > 45 && now - stepTime > 1.5;

            if (now - startTime > 180) { Debug.LogError("[Instituto] Capturas: tiempo agotado."); Finish(); return; }
            if (!settled) return;

            switch (step)
            {
                // JUGAR ya no se confirma aquí: carga la escena del aula (PlayLauncher) y se acabarían las capturas.
                case 0: Shoot($"{tag}_1_tablon"); controller.Select(1, instant: true); break; // AJUSTES es la segunda opción.
                case 1: Shoot($"{tag}_3_tablon_ajustes"); controller.Confirm(controller.Selected); break;
                case 2: Shoot($"{tag}_4_ajustes"); controller.ReturnHome(); break;
                case 3: controller.Select(2, instant: true); controller.Confirm(controller.Selected); break; // CRÉDITOS.
                default: Shoot($"{tag}_5_creditos"); Finish(); return;
            }
            step++;
            stepFrame = Time.frameCount;
            stepTime = now;
        }

        private static void Finish()
        {
            SessionState.SetBool(CaptureKey, false);
            EditorApplication.update -= CaptureStep;
            EditorApplication.Exit(0);
        }

        private static void Shoot(string name)
        {
            var camera = Camera.main;
            var rt = new RenderTexture(1920, 1080, 24);
            var previous = camera.targetTexture;
            camera.targetTexture = rt;
            camera.Render();
            camera.targetTexture = previous;

            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            Directory.CreateDirectory("Captures");
            string path = Path.GetFullPath($"Captures/{name}.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            Debug.Log($"[Instituto] Captura: {path}");
        }
    }
}
