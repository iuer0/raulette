// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using System.Linq;
using SemestreFinal.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SemestreFinal.Editor
{
    /// <summary>
    /// Une el menú con la partida: Build Settings (menú primero, luego el aula), el lanzador de JUGAR en el menú
    /// y que el botón Play del editor empiece siempre por el menú (se puede desactivar desde el menú Semestre Final).
    /// </summary>
    [InitializeOnLoad]
    public static class GameFlowSetup
    {
        private const string MenuScene = "Assets/SemestreFinal/Scenes/MainMenu.unity";
        private const string GameScene = "Assets/SemestreFinal/Scenes/AulaProfesores.unity";
        private const string PrefKey = "SemestreFinal.PlayDesdeMenu";
        private const string ToggleItem = "Semestre Final/Play empieza en el menú";

        static GameFlowSetup()
        {
            if (Application.isBatchMode) return; // Las grabaciones por comandos abren la escena que necesitan.
            EditorApplication.delayCall += Apply;
        }

        private static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        private static void Apply()
        {
            EditorSceneManager.playModeStartScene = Enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScene) : null;
            UnityEditor.Menu.SetChecked(ToggleItem, Enabled);
        }

        [MenuItem(ToggleItem)]
        private static void Toggle()
        {
            Enabled = !Enabled;
            Apply();
            Debug.Log(Enabled
                ? "[Instituto] Play empieza en el menú (aunque tengas abierta otra escena)."
                : "[Instituto] Play empieza en la escena abierta.");
        }

        /// <summary>
        /// Uso: Unity.exe -batchmode -projectPath ... -executeMethod SemestreFinal.Editor.GameFlowSetup.Integrate -quit
        /// </summary>
        [MenuItem("Semestre Final/Unir menú y partida")]
        public static void Integrate()
        {
            // 1. Build Settings: menú (escena inicial del juego) y aula, por ese orden; el resto se queda detrás tal cual.
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != MenuScene && s.path != GameScene).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(GameScene, true));
            scenes.Insert(0, new EditorBuildSettingsScene(MenuScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Instituto] Build Settings: " + string.Join(", ", EditorBuildSettings.scenes.Select(s => $"{s.path} ({(s.enabled ? "sí" : "no")})")));

            // 2. Lanzador de JUGAR en el menú (sin regenerar la escena: solo se añade si falta).
            var scene = EditorSceneManager.OpenScene(MenuScene);
            var controller = Object.FindAnyObjectByType<MenuController>();
            if (controller == null)
            {
                Debug.LogError("[Instituto] No hay MenuController en el menú.");
                return;
            }
            var launcher = controller.GetComponent<PlayLauncher>();
            if (launcher == null)
            {
                launcher = controller.gameObject.AddComponent<PlayLauncher>();
                var so = new SerializedObject(launcher);
                so.FindProperty("controller").objectReferenceValue = controller;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[Instituto] Añadido PlayLauncher al menú.");
            }
            else Debug.Log("[Instituto] El menú ya tenía PlayLauncher.");
        }
    }
}
