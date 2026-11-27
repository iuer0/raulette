using System;
using System.Collections.Generic;
using System.IO;
using Lacetania.Roulette;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lacetania.Editor
{
    public static class CinematicEffects
    {
        private const string Folder = "Assets/Juego/Materials/Effects";
        private const string Device = "Assets/Juego/Models/Objetos/Defibrillator";
        [Serializable] private class MaterialInfo { public string name, texture; public float[] color; }
        [Serializable] private class Manifest { public MaterialInfo[] materials; }

        public static void Configure(TableView view)
        {
            Directory.CreateDirectory(Folder);
            var fire = ParticleMaterial("FuegoParticulas", true);
            var smoke = ParticleMaterial("HumoParticulas", false);
            foreach (var character in new[] { view.guille, view.raul })
            {
                var effect = character.flash.GetComponent<MuzzleParticles>();
                effect.fireMaterial = fire;
                effect.smokeMaterial = smoke;
                effect.burstLight = character.flashLight;
                character.flashLight.range = .48f;
                character.flashLight.intensity = .65f;
            }
            var tableEffect = view.muzzleFlash.GetComponent<MuzzleParticles>();
            tableEffect.fireMaterial = fire;
            tableEffect.smokeMaterial = smoke;
            tableEffect.burstLight = view.flashLight;
            for (int player = 0; player < 2; player++)
            {
                var hit = view.players[player].GetComponent<PlayerHitEffect>();
                hit.chair = GameObject.Find("Silla_Jugador" + (player + 1)).transform;
                hit.defibrillator = CreateDevice(player, view, fire);
            }
            Lighting();
        }

        private static Material ParticleMaterial(string name, bool additive)
        {
            string texturePath = Folder + "/ParticulaSuave.asset";
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (mask == null)
            {
                mask = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                mask.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f;
                        float radius = dx * dx + dy * dy;
                        float alpha = Mathf.Pow(Mathf.Clamp01(1 - radius), 2.5f);
                        alpha *= .65f + .35f * Mathf.PerlinNoise(x * .16f, y * .16f);
                        mask.SetPixel(x, y, new Color(1, 1, 1, alpha));
                    }
                mask.Apply();
                AssetDatabase.CreateAsset(mask, texturePath);
            }
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", mask);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1);
            material.SetFloat("_Blend", additive ? 2 : 0);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static DefibrillatorSequence CreateDevice(int player, TableView view, Material sparks)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Device + "/Defibrillator.fbx");
            if (prefab == null) throw new Exception("Falta el desfibrilador exportado");
            var root = new GameObject("Desfibrilador_J" + (player + 1));
            var device = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(device, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            device.transform.SetParent(root.transform, false);
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Device + "/materials.json"));
            foreach (var renderer in device.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    string sourceName = materials[i] != null ? materials[i].name : "";
                    var info = Array.Find(manifest.materials, entry => entry.name == sourceName || entry.name.Replace(" ", "_") == sourceName);
                    if (renderer.name.StartsWith("Wire_")) info = Array.Find(manifest.materials, entry => entry.name == "coils");
                    if (info == null) throw new Exception("Material de desfibrilador no reconocido: " + renderer.name + "/" + sourceName);
                    string path = Device + "/" + info.name.Replace(" ", "_") + ".mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (mat == null)
                    {
                        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        AssetDatabase.CreateAsset(mat, path);
                    }
                    mat.name = info.name;
                    mat.color = new Color(info.color[0], info.color[1], info.color[2], info.color[3]).gamma;
                    mat.mainTexture = string.IsNullOrEmpty(info.texture) ? null :
                        AssetDatabase.LoadAssetAtPath<Texture2D>(Device + "/Textures/" + info.texture);
                    mat.SetFloat("_Smoothness", .26f);
                    if (info.name == "screen")
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", new Color(.04f, .18f, .23f));
                    }
                    if (info.name == "pucks")
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", Color.black);
                    }
                    EditorUtility.SetDirty(mat);
                    materials[i] = mat;
                }
                renderer.sharedMaterials = materials;
            }
            var body = device.transform.Find("Defibrillator_Body").GetComponent<Renderer>();
            float scale = .30f / Mathf.Max(body.bounds.size.x, body.bounds.size.y, body.bounds.size.z);
            device.transform.localScale = Vector3.one * scale;
            float sign = player == 0 ? -1f : 1f;
            Vector3 home = new Vector3(player == 0 ? -.72f : .72f, .66f, sign * .79f);
            device.transform.rotation = Quaternion.FromToRotation(Vector3.left, new Vector3(-home.x, 0, -home.z).normalized);
            device.transform.position += home - body.bounds.center + Vector3.up * body.bounds.extents.y;
            var cart = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cart.name = "Soporte_desfibrilador";
            cart.transform.SetParent(root.transform);
            cart.transform.position = home - Vector3.up * .34f;
            cart.transform.localScale = new Vector3(.34f, .64f, .32f);
            string cartPath = Folder + "/SoporteDesfibrilador.mat";
            var cartMaterial = AssetDatabase.LoadAssetAtPath<Material>(cartPath);
            if (cartMaterial == null)
            {
                cartMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                cartMaterial.color = new Color(.10f, .12f, .13f);
                AssetDatabase.CreateAsset(cartMaterial, cartPath);
            }
            cart.GetComponent<Renderer>().sharedMaterial = cartMaterial;
            UnityEngine.Object.DestroyImmediate(cart.GetComponent<Collider>());
            var sequence = root.AddComponent<DefibrillatorSequence>();
            sequence.character = player == 0 ? view.guille : view.raul;
            sequence.audioManager = view.GetComponent<GameAudio>();
            sequence.cameraRig = view.cameraRig;
            sequence.sparkMaterial = sparks;
            sequence.paddles = new Transform[2];
            sequence.leads = new LineRenderer[2];
            sequence.sockets = new Transform[2];
            sequence.contacts = new Transform[2];
            var skin = sequence.character.model.GetComponentInChildren<SkinnedMeshRenderer>();
            var baked = new Mesh();
            skin.BakeMesh(baked);
            var vertices = baked.vertices;
            // The supplied FBX carries scale compensation in its skin matrices.
            // BakeMesh already includes it, so applying lossyScale again enlarges the surface.
            for (int vertex = 0; vertex < vertices.Length; vertex++)
                vertices[vertex] = skin.transform.position + skin.transform.rotation * vertices[vertex];
            var triangles = baked.triangles;
            Transform chest = null;
            foreach (var bone in sequence.character.model.GetComponentsInChildren<Transform>())
                if (bone.name == "DEF-spine.003") chest = bone;
            if (chest == null) throw new Exception("Falta el anclaje del pecho");
            var cables = new List<Renderer>();
            foreach (var renderer in device.GetComponentsInChildren<Renderer>())
                if (renderer.name.StartsWith("Cable_") || renderer.name.StartsWith("Wire_")) cables.Add(renderer);
            sequence.storedCables = cables.ToArray();
            for (int i = 0; i < 2; i++)
            {
                var paddle = device.transform.Find(i == 0 ? "Paddle_Left" : "Paddle_Right");
                var holder = new GameObject("Pala_" + i).transform;
                holder.SetParent(root.transform);
                holder.position = paddle.GetComponent<Renderer>().bounds.center;
                paddle.SetParent(holder, true);
                sequence.paddles[i] = holder;
                var contact = new GameObject("Contacto_torax_" + i).transform;
                contact.SetParent(chest);
                Vector3 side = (sequence.character.rightUpperArm.position - sequence.character.leftUpperArm.position).normalized;
                Vector3 aim = sequence.character.head.position - Vector3.up * (i == 0 ? .11f : .24f) + side * (i == 0 ? -.09f : .09f);
                Vector3 forward = sequence.character.model.forward;
                Vector3 surface = FindSurface(new Ray(aim + forward * .8f, -forward), vertices, triangles);
                float thickness = paddle.GetComponent<Renderer>().bounds.extents.y;
                contact.SetPositionAndRotation(surface + forward * thickness, Quaternion.LookRotation(forward));
                sequence.contacts[i] = contact;
                var socket = new GameObject("Conexion_" + i).transform;
                socket.SetParent(root.transform);
                socket.position = body.bounds.center + Vector3.right * ((i == 0 ? -1 : 1) * .08f);
                sequence.sockets[i] = socket;
                var cable = new GameObject("Cable_flexible_" + i).AddComponent<LineRenderer>();
                cable.transform.SetParent(root.transform);
                cable.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Device + "/coils.mat");
                cable.positionCount = 12;
                cable.startWidth = cable.endWidth = .005f;
                cable.useWorldSpace = true;
                cable.enabled = false;
                sequence.leads[i] = cable;
            }
            UnityEngine.Object.DestroyImmediate(baked);
            sequence.chargeLight = new GameObject("Descarga_luz").AddComponent<Light>();
            sequence.chargeLight.transform.SetParent(root.transform);
            sequence.chargeLight.transform.position = home + Vector3.up * .22f;
            sequence.chargeLight.type = LightType.Point;
            sequence.chargeLight.range = 1.2f;
            sequence.chargeLight.color = new Color(.3f, .7f, 1f);
            sequence.chargeLight.intensity = .04f;
            sequence.screen = body;
            sequence.screenMaterial = Array.FindIndex(body.sharedMaterials, mat => mat.name == "screen");
            if (sequence.screenMaterial < 0) throw new Exception("Pantalla de desfibrilador ausente");
            return sequence;
        }

        internal static Vector3 FindSurface(Ray ray, Vector3[] vertices, int[] triangles)
        {
            float nearest = float.MaxValue;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]], edge1 = vertices[triangles[i + 1]] - a, edge2 = vertices[triangles[i + 2]] - a;
                Vector3 p = Vector3.Cross(ray.direction, edge2);
                float determinant = Vector3.Dot(edge1, p);
                if (Mathf.Abs(determinant) < .0000001f) continue;
                Vector3 offset = ray.origin - a;
                float u = Vector3.Dot(offset, p) / determinant;
                if (u < 0 || u > 1) continue;
                Vector3 q = Vector3.Cross(offset, edge1);
                float v = Vector3.Dot(ray.direction, q) / determinant;
                if (v < 0 || u + v > 1) continue;
                float distance = Vector3.Dot(edge2, q) / determinant;
                if (distance > 0 && distance < nearest) nearest = distance;
            }
            if (nearest > 1.5f) throw new Exception("No se encontró la superficie del pecho para la pala");
            return ray.GetPoint(nearest);
        }

        private static void Lighting()
        {
            var stage = GameObject.Find("Aula_Profesores_Referencia").transform;
            var lights = stage.GetComponentsInChildren<Light>();
            Light key = null;
            float distance = float.MaxValue;
            foreach (var light in lights)
            {
                Debug.Log("[Lighting] " + light.transform.parent.name + "/" + light.name + " " + light.transform.position + " intensity=" + light.intensity);
                light.intensity *= .40f;
                light.shadows = LightShadows.None;
                float near = Vector3.Distance(light.transform.position, new Vector3(0, 2.6f, 0));
                if (light.transform.position.y > 2 && near < distance) { key = light; distance = near; }
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.14f, .16f, .19f);
            RenderSettings.ambientEquatorColor = new Color(.095f, .105f, .12f);
            RenderSettings.ambientGroundColor = new Color(.045f, .04f, .035f);
            RenderSettings.reflectionIntensity = .35f;
            var mapped = new Dictionary<Material, Material>();
            foreach (var renderer in stage.GetComponentsInChildren<Renderer>())
            {
                var assigned = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < assigned.Length; i++)
                {
                    var original = assigned[i];
                    if (original == null || !original.HasProperty("_EmissionColor") || !original.IsKeywordEnabled("_EMISSION")) continue;
                    if (!mapped.TryGetValue(original, out var dimmed))
                    {
                        string path = Folder + "/Ambiente_" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(original)) + ".mat";
                        dimmed = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (dimmed == null) { dimmed = new Material(original); AssetDatabase.CreateAsset(dimmed, path); }
                        dimmed.CopyPropertiesFromMaterial(original);
                        float emissionScale = original.name == "M_PantallaEncendida" ? .47f : .38f;
                        dimmed.SetColor("_EmissionColor", original.GetColor("_EmissionColor") * emissionScale);
                        EditorUtility.SetDirty(dimmed);
                        mapped.Add(original, dimmed);
                    }
                    assigned[i] = dimmed;
                    changed = true;
                }
                if (changed) renderer.sharedMaterials = assigned;
            }
            if (key != null)
            {
                key.intensity *= 1.35f;
                key.shadows = LightShadows.Soft;
                key.shadowBias = .025f;
                key.shadowNormalBias = .25f;
                key.shadowCustomResolution = 512;
            }
            ConfigureCeilingLights(stage);
            foreach (var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.name.StartsWith("Relleno_partida")) light.intensity = .50f;
        }

        public static void ConfigureCeilingLights(Transform stage)
        {
            foreach (var light in stage.Find("Iluminacion").GetComponentsInChildren<Light>(true))
            {
                var tube = light.transform.parent.Find("Tubo")?.GetComponent<Renderer>();
                if (tube == null) continue;
                var flicker = light.GetComponent<LampFlicker>();
                if (flicker == null) flicker = light.gameObject.AddComponent<LampFlicker>();
                flicker.source = light;
                flicker.tubes = new[] { tube };
                light.enabled = false;
            }
        }
    }
}
