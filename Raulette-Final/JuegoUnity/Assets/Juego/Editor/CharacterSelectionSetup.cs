using System.IO;
using Lacetania.Roulette;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Lacetania.Editor
{
    public static class CharacterSelectionSetup
    {
        private const string RosterPath = "Assets/Juego/Resources/CharacterRoster.asset";
        private const string Portraits = "Assets/Juego/Textures/Personajes";

        public static void Integrate()
        {
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            var view = Object.FindFirstObjectByType<TableView>();
            Configure(view);
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            EditorSceneManager.SaveScene(view.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[CharacterSelection] Retratos y asignación de personajes preparados.");
        }

        public static void Configure(TableView view)
        {
            Directory.CreateDirectory("Assets/Juego/Resources");
            Directory.CreateDirectory(Portraits);
            AssetDatabase.Refresh();
            var roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(RosterPath);
            if (roster == null)
            {
                roster = ScriptableObject.CreateInstance<CharacterRoster>();
                AssetDatabase.CreateAsset(roster, RosterPath);
                roster.characters = new[] {
                    new CharacterRoster.Character { id = "guille", displayName = "Guille" },
                    new CharacterRoster.Character { id = "raul", displayName = "Raúl" }
                };
            }
            var setup = view.GetComponent<CharacterSeatSetup>() ?? view.gameObject.AddComponent<CharacterSeatSetup>();
            // Keep future entries when updating this scene.
            if (setup.available.Length == 0)
                setup.available = new[] {
                    new CharacterSeatSetup.SceneCharacter { id = "guille", actor = view.guille, firstPersonArms = view.firstPersonArms },
                    new CharacterSeatSetup.SceneCharacter { id = "raul", actor = view.raul, firstPersonArms = view.firstPersonRaulArms }
                };
            JoanRamonRegistration.Configure(view, setup, roster);
            AlbertRegistration.Configure(view, setup, roster);
            foreach (var character in setup.available)
            {
                var entry = roster.Find(character.id);
                if (entry == null) continue;
                string path = Portraits + "/" + character.id + ".png";
                if (!File.Exists(path) || character.id=="albert") RenderPortrait(character.actor, path);
                entry.portrait = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            EditorUtility.SetDirty(roster);
            EditorUtility.SetDirty(setup);
        }

        private static void RenderPortrait(RaulAnimation actor, string path)
        {
            bool wasActive = actor.gameObject.activeSelf;
            actor.gameObject.SetActive(true);
            actor.Sample(1);
            actor.ShowGun(false);
            var transforms = actor.GetComponentsInChildren<Transform>(true);
            var layers = new int[transforms.Length];
            for (int i = 0; i < transforms.Length; i++)
            { layers[i] = transforms[i].gameObject.layer; transforms[i].gameObject.layer = 30; }
            var root = new GameObject("Estudio_retrato_temporal");
            var camera = root.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.025f, .033f, .034f);
            camera.cullingMask = 1 << 30;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 6;
            camera.fieldOfView = 32f;
            camera.GetUniversalAdditionalCameraData().SetRenderer(TableCameraRig.RetroRendererIndex);
            Vector3 target = actor.head.position + Vector3.up * .075f;
            Vector3 side = (actor.rightUpperArm.position - actor.leftUpperArm.position).normalized;
            var position = target + actor.model.forward * .94f + side * .06f + Vector3.up * .025f;
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
            LightFor(root.transform, position + side * .35f + Vector3.up * .30f, target, new Color(1, .87f, .72f), .65f);
            LightFor(root.transform, target - side * .4f + actor.model.forward * .35f, target, new Color(.53f, .70f, .79f), .27f);
            var rt = new RenderTexture(512, 576, 24);
            var previous = RenderTexture.active;
            camera.targetTexture = rt;
            camera.Render(); camera.Render();
            RenderTexture.active = rt;
            var image = new Texture2D(512, 576, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 512, 576), 0, 0); image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            camera.targetTexture = null; RenderTexture.active = previous;
            Object.DestroyImmediate(image); Object.DestroyImmediate(rt); Object.DestroyImmediate(root);
            for (int i = 0; i < transforms.Length; i++) transforms[i].gameObject.layer = layers[i];
            actor.gameObject.SetActive(wasActive);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static void LightFor(Transform root, Vector3 point, Vector3 target, Color color, float intensity)
        {
            var light = new GameObject("Luz_retrato").AddComponent<Light>();
            light.transform.SetParent(root);
            light.transform.SetPositionAndRotation(point, Quaternion.LookRotation(target - point));
            light.type = LightType.Point;
            light.range = 2.2f;
            light.color = color;
            light.intensity = intensity;
            light.cullingMask = 1 << 30;
            light.shadows = LightShadows.None;
        }
    }
}
