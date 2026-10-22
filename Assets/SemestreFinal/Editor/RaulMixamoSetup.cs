// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using System.Linq;
using SemestreFinal.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SemestreFinal.Editor
{
    /// <summary>
    /// Prepara las animaciones de Mixamo del profesor: importación Humanoid con un único esqueleto (el del aplauso)
    /// y un Animator Controller con Reposo → Aplauso → Apoyarse (ver <see cref="TeacherSequence"/>).
    /// </summary>
    internal static class RaulMixamoSetup
    {
        public const string Folder = "Assets/SemestreFinal/Art/Characters/Raul/Mixamo";
        public const string ModelPath = Folder + "/Raul_Aplauso.fbx"; // "With Skin": define el esqueleto (Avatar).
        private const string IdlePath = Folder + "/Raul_Reposo.fbx";
        private const string LeanPath = Folder + "/Raul_Apoyarse.fbx";
        private const string ControllerPath = Folder + "/AC_Raul.controller";

        public static bool Available =>
            AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath) != null &&
            AssetDatabase.LoadAssetAtPath<GameObject>(IdlePath) != null &&
            AssetDatabase.LoadAssetAtPath<GameObject>(LeanPath) != null;

        /// <summary>Configura los FBX y crea (o rehace) el Animator Controller. Devuelve el controller.</summary>
        public static AnimatorController Setup()
        {
            // El aplauso va en bucle: dura lo que tarde el jugador en acercarse (ver TeacherSequence).
            Configure(ModelPath, TeacherSequence.Clap, loop: true, sourceAvatar: null);
            AddClapEvents(ModelPath);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isHuman)
                Debug.LogError("[Instituto] El FBX del aplauso no ha generado un Avatar Humanoid válido.");
            Configure(IdlePath, TeacherSequence.Idle, loop: true, sourceAvatar: avatar);
            Configure(LeanPath, TeacherSequence.Lean, loop: true, sourceAvatar: avatar);

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
                AssetDatabase.DeleteAsset(ControllerPath); // Se genera siempre igual desde aquí.
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var layers = controller.layers;
            layers[0].iKPass = true; // Necesario para AnimatorLookAt.
            controller.layers = layers;

            var sm = controller.layers[0].stateMachine;
            var idle = sm.AddState(TeacherSequence.Idle);
            idle.motion = Clip(IdlePath);
            var clap = sm.AddState(TeacherSequence.Clap);
            clap.motion = Clip(ModelPath);
            var lean = sm.AddState(TeacherSequence.Lean);
            lean.motion = Clip(LeanPath);
            sm.defaultState = idle;

            AssetDatabase.SaveAssets();
            Debug.Log($"[Instituto] Mixamo: avatar humano={avatar != null && avatar.isHuman}, clips: " +
                      $"{idle.motion?.name}, {clap.motion?.name}, {lean.motion?.name}");
            return controller;
        }

        private static void Configure(string path, string clipName, bool loop, Avatar sourceAvatar)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Human;
            if (sourceAvatar == null)
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            else
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = sourceAvatar;
            }
            importer.SaveAndReimport(); // Primero el rig, para que existan los clips por defecto.

            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = clipName;
                clip.loopTime = loop;
                // Sentado: la raíz no se mueve (nada de deslizarse fuera de la silla).
                clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = clip.keepOriginalPositionY = clip.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        /// <summary>
        /// Busca los instantes en que las manos se juntan (mínimos de distancia entre ambas) y pone en ellos
        /// un evento de animación "Palmada" (lo recibe <see cref="SemestreFinal.Audio.ClapSound"/>).
        /// </summary>
        private static void AddClapEvents(string path)
        {
            var clip = Clip(path);
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                var animator = go.GetComponent<Animator>();
                var left = animator != null ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;
                var right = animator != null ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
                if (clip == null || left == null || right == null)
                {
                    Debug.LogWarning("[Instituto] Aplauso: no se pueden localizar las manos; sin eventos de palmada.");
                    return;
                }

                const float step = 1f / 60f;
                var distances = new System.Collections.Generic.List<float>();
                for (float t = 0f; t <= clip.length; t += step)
                {
                    clip.SampleAnimation(go, t);
                    distances.Add(Vector3.Distance(left.position, right.position));
                }
                float min = distances.Min(), max = distances.Max();
                float threshold = min + (max - min) * 0.25f;

                var times = new System.Collections.Generic.List<float>();
                for (int i = 1; i < distances.Count - 1; i++)
                {
                    bool localMin = distances[i] <= distances[i - 1] && distances[i] < distances[i + 1];
                    float time = i * step;
                    if (localMin && distances[i] < threshold && (times.Count == 0 || time - times[times.Count - 1] > 0.25f))
                        times.Add(time);
                }
                Debug.Log($"[Instituto] Aplauso: manos {min:0.00}–{max:0.00} m, {times.Count} palmadas en " +
                          string.Join(", ", times.Select(t => t.ToString("0.00"))) + " s");

                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                var clips = importer.clipAnimations;
                foreach (var c in clips)
                    c.events = times.Select(t => new AnimationEvent { time = t / clip.length, functionName = "Palmada" }).ToArray();
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static AnimationClip Clip(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
    }
}
