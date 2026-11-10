using System;
using Lacetania.Roulette;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lacetania.Editor
{
    public static class CinematicEffects
    {
        private const string Effects = "Assets/Juego/Materials/Effects/";

        public static void ApplyToGameScene()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            Configure(UnityEngine.Object.FindFirstObjectByType<TableView>());
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void Configure(TableView table)
        {
            var flash = table.muzzleFlash;
            var particles = flash.GetComponent<MuzzleParticles>();
            if (particles == null)
            {
                foreach (var renderer in flash.GetComponentsInChildren<MeshRenderer>(true))
                {
                    renderer.enabled = false;
                }

                particles = flash.gameObject.AddComponent<MuzzleParticles>();
            }
            particles.fireMaterial = AssetDatabase.LoadAssetAtPath<Material>(Effects + "FuegoParticulas.mat");
            particles.smokeMaterial = AssetDatabase.LoadAssetAtPath<Material>(Effects + "HumoParticulas.mat");
            particles.burstLight = table.flashLight;
            if (particles.fireMaterial == null || particles.smokeMaterial == null)
                throw new InvalidOperationException("Faltan los materiales de partículas.");
            table.flashLight.range = .48f;
            table.flashLight.intensity = .65f;

            var lamp = GameObject.Find("Lámpara_sobre_mesa").GetComponent<Light>();
            if (lamp.GetComponent<LampFlicker>() == null)
            {
                ConfigureLamp(lamp);
                foreach (var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (light.name.StartsWith("Luz_roja_ambiente", StringComparison.Ordinal) ||
                        light.name.StartsWith("Luz_de_objetos_", StringComparison.Ordinal))
                        light.intensity *= .65f;
                    else if (light.name == "Luz_de_relleno_frontal")
                        light.intensity *= .75f;
                }
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.15f, .16f, .19f);
            RenderSettings.ambientEquatorColor = new Color(.10f, .105f, .12f);
            RenderSettings.ambientGroundColor = new Color(.055f, .045f, .04f);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Juego/Materials/JuegoURP.asset");
            var settings = new SerializedObject(pipeline);
            settings.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
            settings.FindProperty("m_SoftShadowsSupported").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureLamp(Light lamp)
        {
            var housing = GameObject.Find("Lámpara_carcasa").transform;
            var material = AssetDatabase.LoadAssetAtPath<Material>(Effects + "Luminaria.mat");
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.color = new Color(.24f, .22f, .18f);
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", new Color(1.1f, .88f, .60f));
                AssetDatabase.CreateAsset(material, Effects + "Luminaria.mat");
            }

            Vector3 bottom = housing.position - Vector3.up * (housing.localScale.y * .5f);
            var tube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tube.name = "Tubo_emisivo";
            tube.transform.SetPositionAndRotation(bottom - Vector3.up * .008f, housing.rotation);
            tube.transform.localScale = new Vector3(housing.localScale.x * .87f, .016f, housing.localScale.z * .62f);
            UnityEngine.Object.DestroyImmediate(tube.GetComponent<Collider>());
            var renderer = tube.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            lamp.transform.position = bottom - Vector3.up * .035f;
            lamp.intensity *= .73f;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowCustomResolution = 512;
            var flicker = lamp.gameObject.AddComponent<LampFlicker>();
            flicker.source = lamp;
            flicker.tubes = new[] { renderer };
        }
    }
}
