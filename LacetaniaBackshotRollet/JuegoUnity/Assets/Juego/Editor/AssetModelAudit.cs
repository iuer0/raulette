using System.IO;
using UnityEditor;
using UnityEngine;

namespace Lacetania.Editor
{
    public static class AssetModelAudit
    {
        [MenuItem("Lacetania/Auditar modelos suministrados")]
        public static void Run()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Juego/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                var instance = Object.Instantiate(prefab);
                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                {
                    Debug.Log($"[AssetAudit] {Path.GetFileName(path)}: sin renderizadores; {path}");
                    Object.DestroyImmediate(instance);
                    continue;
                }
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                Debug.Log($"[AssetAudit] {Path.GetFileName(path)}: renderizadores={renderers.Length}, bounds={bounds.size}, centro={bounds.center}, cámaras={instance.GetComponentsInChildren<Camera>(true).Length}, luces={instance.GetComponentsInChildren<Light>(true).Length}; {path}");
                foreach (var renderer in renderers)
                {
                    string material = renderer.sharedMaterial == null ? "SIN MATERIAL" : renderer.sharedMaterial.name;
                    Debug.Log($"[AssetAudit]   {renderer.name}: {renderer.GetType().Name}, center={renderer.bounds.center}, bounds={renderer.bounds.size}, material={material}");
                }
                Object.DestroyImmediate(instance);
            }
        }
    }
}
