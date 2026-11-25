using System;
using System.IO;
using System.Linq;
using Lacetania.Roulette;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lacetania.Editor
{
    public static class ItemAnimationImport
    {
        public static void AuditBasis()
        {
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            var view = UnityEngine.Object.FindFirstObjectByType<TableView>();
            var actor = view.guille;
            actor.Sample(1);
            var clone = UnityEngine.Object.Instantiate(view.itemPlayback.sources[0], actor.model, false);
            view.itemPlayback.takes[0].SampleAnimation(clone, 2.4f);
            var targetRig = actor.model.GetComponentsInChildren<Transform>().First(t => t.name == "root").parent;
            foreach (var root in new[] { actor.model, targetRig, clone.transform, clone.transform.Find("MotionRig") })
                Debug.Log("[Basis] " + root.name + " local=" + root.localPosition + " rot=" + root.localEulerAngles +
                    " scale=" + root.localScale + " lossy=" + root.lossyScale);
            foreach (string name in new[] { "root", "DEF-spine", "DEF-spine.001", "DEF-spine.006", "DEF-hand.L" })
            {
                var target = actor.model.GetComponentsInChildren<Transform>().First(t => t.name == name);
                var source = clone.GetComponentsInChildren<Transform>().First(t => t.name == name);
                foreach (var pair in new[] { ("target", target), ("source", source) })
                    Debug.Log("[Basis] " + pair.Item1 + " " + name + " parent=" + pair.Item2.parent.name +
                        " local=" + pair.Item2.localPosition + " rot=" + pair.Item2.localEulerAngles + " scale=" +
                        pair.Item2.localScale + " world=" + pair.Item2.position);
            }
        }

        private const string Folder = "Assets/Juego/Models/ItemAnimations/";
        [Serializable] private class Manifest { public string key; public int fps, frames; public MaterialInfo[] materials; }
        [Serializable] private class MaterialInfo { public string name, texture; public float[] color; public float metallic, roughness; }

        public static void Integrate()
        {
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            var view = UnityEngine.Object.FindFirstObjectByType<TableView>();
            Configure(view);
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            EditorSceneManager.SaveScene(view.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[ItemAnimations] Tres tomas integradas con sus objetos, materiales y texturas.");
        }

        public static void Configure(TableView view)
        {
            var playback = view.GetComponent<ItemAnimationPlayback>() ?? view.gameObject.AddComponent<ItemAnimationPlayback>();
            view.itemPlayback = playback;
            string[] names = { "Lupa", "Monster", "Pildoras", "Fumar" };
            Array.Resize(ref playback.sources,4);Array.Resize(ref playback.takes,4);
            for (int i = 0; i < names.Length; i++)
            {
                string folder = Folder + names[i] + "/";
                string path = folder + names[i] + ".fbx";
                var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(folder + "manifest.json"));
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType = ModelImporterAnimationType.Legacy;
                importer.importAnimation = true;
                importer.animationCompression = ModelImporterAnimationCompression.Off;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                importer.clipAnimations = new[] { new ModelImporterClipAnimation {
                    name = "Usar_" + names[i], firstFrame = 0, lastFrame = manifest.frames - 1,
                    loopTime = false, wrapMode = WrapMode.ClampForever } };
                importer.SaveAndReimport();
                foreach (var info in manifest.materials)
                {
                    string materialPath = folder + info.name + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (material == null)
                    {
                        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        AssetDatabase.CreateAsset(material, materialPath);
                    }
                    material.color = new Color(info.color[0], info.color[1], info.color[2], info.color[3]).gamma;
                    material.SetFloat("_Smoothness", Mathf.Clamp(1 - info.roughness, .05f, .5f));
                    material.SetFloat("_Metallic", info.metallic);
                    if (info.name == "Item_Lupa_1")
                    {
                        material.color = new Color(.54f, .65f, .65f, .15f);
                        material.SetFloat("_Surface", 1f);
                        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                        material.SetFloat("_ZWrite", 0f);
                        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        material.SetOverrideTag("RenderType", "Transparent");
                        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    }
                    if (info.texture == "existing-monster") material.mainTexture = view.itemMaterials[(int)ItemKind.Bebida].mainTexture;
                    else if (!string.IsNullOrEmpty(info.texture)) material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + info.texture);
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), info.name), material);
                    EditorUtility.SetDirty(material);
                }
                importer.SaveAndReimport();
                playback.sources[i] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                playback.takes[i] = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
                if (Mathf.Abs(playback.takes[i].length - (manifest.frames - 1f) / manifest.fps) > .08f)
                    throw new Exception("Duración incorrecta de " + names[i] + ": " + playback.takes[i].length);
                Debug.Log("[ItemAnimations] " + names[i] + " duración=" + playback.takes[i].length + "s");
            }
            EditorUtility.SetDirty(playback);
            EditorUtility.SetDirty(view);
        }
    }
}
