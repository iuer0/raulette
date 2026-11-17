// Lacetania Backshot Rollet · Importació de les animacions del Raül fetes a Blender
// (Animacions/exportar_unity.py). Si al costat de l'FBX hi ha <nom>.events.json, aquest script:
//   - importa l'FBX com a Generic (no Humanoid: les mans han de coincidir exactament amb els objectes),
//   - sense compressió d'animació (contactes mà-esposes / mà-pistola),
//   - amb fins a 8 ossos per vèrtex (el model en fa servir fins a 13; amb 4 els avantbraços es deformen diferent),
//   - un sol clip amb el nom de l'acció de Blender i els marcadors com a animation events
//     (funció OnAnimEvent(string) -> component RaulAnimEvents).
// El .events.json mana: si es canvia el clip a mà a l'Inspector, en reimportar es torna a posar com diu el json.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Lacetania.Animacions.Editor
{
    internal sealed class RaulAnimacionsImporter : AssetPostprocessor
    {
        [System.Serializable]
        private sealed class EventInfo
        {
            public string name;
            public int frame;
        }

        [System.Serializable]
        private sealed class ClipInfo
        {
            public string clip;
            public int fps;
            public int frame_start;
            public int frame_end;
            public bool loop;
            public EventInfo[] events;
        }

        private ClipInfo ReadInfo()
        {
            if (!assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) return null;
            var json = Path.ChangeExtension(assetPath, ".events.json");
            return File.Exists(json) ? JsonUtility.FromJson<ClipInfo>(File.ReadAllText(json)) : null;
        }

        private void OnPreprocessModel()
        {
            if (ReadInfo() == null) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.skinWeights = ModelImporterSkinWeights.Custom;
            importer.maxBonesPerVertex = 8;
            importer.importCameras = false;
            importer.importLights = false;
        }

        private void OnPreprocessAnimation()
        {
            var info = ReadInfo();
            if (info == null) return;
            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0)
            {
                Debug.LogWarning($"[Raül] {assetPath}: l'FBX no porta cap animació.");
                return;
            }

            var clip = clips[0];
            clip.name = info.clip;
            clip.loopTime = info.loop;
            // Temps dels events normalitzat (0-1) dins del clip: no depèn de com numera Unity els frames del take.
            float span = Mathf.Max(1, info.frame_end - info.frame_start);
            var n = info.events != null ? info.events.Length : 0;
            var events = new AnimationEvent[n];
            for (int i = 0; i < n; i++)
            {
                events[i] = new AnimationEvent
                {
                    functionName = "OnAnimEvent",
                    stringParameter = info.events[i].name,
                    time = Mathf.Clamp01((info.events[i].frame - info.frame_start) / span),
                };
            }
            clip.events = events;
            importer.clipAnimations = new[] { clip };
        }
    }
}
