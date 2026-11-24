// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using System;
using SemestreFinal.Lighting;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static SemestreFinal.Editor.InstitutoEditorUtils;
using Room = SemestreFinal.Editor.MainMenuSceneBuilder;

namespace SemestreFinal.Editor
{
    /// <summary>
    /// Ambiente de la sala: desgaste con URP Decal Projector (sección H.7) y polvo en suspensión
    /// dentro de la luz de cada fuente (sección G). Lo llama <see cref="MainMenuSceneBuilder"/>.
    /// </summary>
    /// <remarks>
    /// Las texturas se generan por código con semillas fijas: el resultado es siempre el mismo y no hay
    /// que importar imágenes. Se pueden sustituir más adelante por las definitivas con el mismo nombre.
    /// Permitido con moderación (sección A): humedad en el techo, pintura desconchada en zócalos, polvo, roces.
    /// Nada de sangre, grafitis ni destrozos.
    /// </remarks>
    internal static class InstitutoAmbience
    {
        private const string TextureFolder = InstitutoTextures.Folder;
        private const string DecalAtlasPath = TextureFolder + "/T_Decals_Desgaste.png";
        private const string MoteTexturePath = TextureFolder + "/T_Polvo_Mota.png";
        private const string HazeTexturePath = TextureFolder + "/T_Polvo_Neblina.png";

        /// <summary>Celdas del atlas compartido T_Decals_Desgaste (2×2).</summary>
        private enum Cell { Humedad = 0, Mugre = 1, Roces = 2, Desconchado = 3 }

        public static void Build(Transform parent)
        {
            var atlas = InstitutoTextures.Generate(DecalAtlasPath, 512, false, DecalAtlasPixel);
            var decal = DecalMaterial(atlas);
            if (decal != null) BuildWear(Group("Desgaste", parent), decal);

            BuildDustOnly(parent);
        }

        /// <summary>Solo el polvo en la luz de cada fluorescente (sirve para cualquier escena del instituto).</summary>
        public static void BuildDustOnly(Transform parent)
        {
            var mote = InstitutoTextures.Generate(MoteTexturePath, 32, false, MotePixel);
            var haze = InstitutoTextures.Generate(HazeTexturePath, 128, false, HazePixel);
            BuildDust(Group("Polvo_En_La_Luz", parent),
                ParticleMaterial("M_Polvo_Mota", mote, new Color(1f, 0.97f, 0.9f, 0.4f)),
                ParticleMaterial("M_Polvo_Neblina", haze, new Color(1f, 0.97f, 0.92f, 0.025f)));
        }

        // =====================================================================
        // Desgaste
        // =====================================================================

        private static void BuildWear(Transform parent, Material material)
        {
            float back = Room.MaxZ, right = Room.MaxX, left = Room.MinX;

            // Humedad en el techo, lejos de las regletas (si no, la mancha caería sobre el tubo).
            Ceiling("Humedad_Techo_Radiador", parent, material, 6.4f, 2.2f, 1.3f, 20f, 0.9f);
            Ceiling("Humedad_Techo_Fondo", parent, material, 8.1f, 10.4f, 1.7f, -35f, 1f);
            Ceiling("Humedad_Techo_Aula", parent, material, 0.4f, 9.1f, 1.1f, 70f, 0.8f);
            Ceiling("Humedad_Techo_Entrada", parent, material, -0.4f, 3.0f, 0.9f, 10f, 0.7f);
            Ceiling("Humedad_Techo_Pasillo", parent, material, 3.0f, -1.0f, 0.8f, -15f, 0.8f);
            Ceiling("Humedad_Techo_F2", parent, material, 2.6f, 3.4f, 1.2f, 40f, 0.9f);
            Ceiling("Humedad_Techo_F4", parent, material, -0.2f, 6.6f, 1.0f, -50f, 0.9f);

            // Humedad que baja por las paredes desde el techo.
            Wall("Humedad_Pared_Derecha", parent, material, new Vector3(right, 2.15f, 5.8f), Vector3.right, new Vector2(1.8f, 1.0f), Cell.Humedad, 0.85f);
            Wall("Humedad_Pared_Derecha_Fondo", parent, material, new Vector3(right, 1.9f, 10.4f), Vector3.right, new Vector2(1.2f, 1.4f), Cell.Humedad, 0.75f);
            Wall("Humedad_Pared_Fondo", parent, material, new Vector3(8.4f, 2.1f, back), Vector3.forward, new Vector2(0.9f, 1.0f), Cell.Humedad, 0.7f);

            // Suciedad acumulada donde se pisa y donde no llega la fregona.
            Floor("Mugre_BajoBanco", parent, material, left + 0.5f, 6.0f, new Vector2(0.9f, 2.2f), 0f, Cell.Mugre, 0.9f);
            Floor("Mugre_BajoTablon", parent, material, left + 0.4f, 3.6f, new Vector2(0.7f, 2.4f), 0f, Cell.Mugre, 0.8f);
            Wall("Mugre_Zocalo_Tablon", parent, material, new Vector3(left, 0.22f, 3.5f), Vector3.left, new Vector2(3.0f, 0.45f), Cell.Mugre, 0.9f);
            Floor("Mugre_Cajas", parent, material, 8.3f, 1.2f, new Vector2(1.4f, 1.4f), 15f, Cell.Mugre, 0.8f);
            Floor("Mugre_Armarios", parent, material, 0.0f, back - 0.8f, new Vector2(2.4f, 0.9f), 0f, Cell.Mugre, 0.8f);
            Floor("Mugre_Umbral", parent, material, 0.7f, Room.ThresholdZ + 0.2f, new Vector2(1.8f, 1.0f), 5f, Cell.Mugre, 0.6f);
            Floor("Mugre_MesaA", parent, material, 1.5f, 4.0f, new Vector2(1.8f, 1.8f), 30f, Cell.Mugre, 0.55f);
            Floor("Mugre_MesaB", parent, material, 3.9f, 6.8f, new Vector2(1.6f, 1.6f), -20f, Cell.Mugre, 0.55f);
            Floor("Mugre_Pasillo", parent, material, -0.5f, -1.8f, new Vector2(2.0f, 2.0f), 45f, Cell.Mugre, 0.7f);
            Floor("Mugre_Salida", parent, material, 6.6f, back - 0.9f, new Vector2(1.2f, 1.2f), 0f, Cell.Mugre, 0.7f);

            // Marcas de arrastrar sillas.
            Floor("Roces_MesaA", parent, material, 1.4f, 3.2f, new Vector2(0.9f, 0.9f), 30f, Cell.Roces, 0.8f);
            Floor("Roces_MesaB", parent, material, 4.4f, 6.0f, new Vector2(0.8f, 0.8f), -40f, Cell.Roces, 0.8f);
            Floor("Roces_Entrada", parent, material, 2.8f, 1.4f, new Vector2(1.1f, 1.1f), 70f, Cell.Roces, 0.6f);
            Floor("Roces_Fondo", parent, material, 6.5f, 9.6f, new Vector2(1.0f, 1.0f), 10f, Cell.Roces, 0.7f);

            // Pintura desconchada en los zócalos (nunca sobre el fieltro del tablón).
            Wall("Desconchado_BajoCristal_1", parent, material, new Vector3(2.2f, 0.3f, back), Vector3.forward, new Vector2(1.0f, 0.45f), Cell.Desconchado, 1f);
            Wall("Desconchado_BajoCristal_2", parent, material, new Vector3(4.3f, 0.7f, back), Vector3.forward, new Vector2(0.6f, 0.5f), Cell.Desconchado, 0.9f);
            Wall("Desconchado_Derecha_1", parent, material, new Vector3(right, 0.25f, 7.6f), Vector3.right, new Vector2(1.4f, 0.4f), Cell.Desconchado, 1f);
            Wall("Desconchado_Derecha_2", parent, material, new Vector3(right, 0.3f, 4.2f), Vector3.right, new Vector2(0.8f, 0.4f), Cell.Desconchado, 0.9f);
            Wall("Desconchado_Izquierda_Banco", parent, material, new Vector3(left, 0.25f, 5.2f), Vector3.left, new Vector2(1.0f, 0.35f), Cell.Desconchado, 0.9f);
            Wall("Desconchado_Izquierda_Entrada", parent, material, new Vector3(left, 0.22f, 0.2f), Vector3.left, new Vector2(0.8f, 0.3f), Cell.Desconchado, 0.8f);
        }

        private static void Ceiling(string name, Transform parent, Material material, float x, float z, float size, float yaw, float opacity) =>
            Decal(name, parent, material, new Vector3(x, Room.CeilingY - 0.12f, z), Quaternion.Euler(-90f, yaw, 0f),
                new Vector2(size, size * 0.85f), Cell.Humedad, opacity);

        private static void Floor(string name, Transform parent, Material material, float x, float z, Vector2 size, float yaw, Cell cell, float opacity) =>
            Decal(name, parent, material, new Vector3(x, 0.12f, z), Quaternion.Euler(90f, yaw, 0f), size, cell, opacity);

        /// <summary>Decal sobre una pared. <paramref name="wallNormalOut"/> apunta desde la sala hacia la pared.</summary>
        private static void Wall(string name, Transform parent, Material material, Vector3 surface, Vector3 wallNormalOut, Vector2 size, Cell cell, float opacity) =>
            Decal(name, parent, material, surface - wallNormalOut * 0.12f, Quaternion.LookRotation(wallNormalOut, Vector3.up), size, cell, opacity);

        private static void Decal(string name, Transform parent, Material material, Vector3 position, Quaternion rotation, Vector2 size, Cell cell, float opacity)
        {
            const float depth = 0.3f;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);

            var projector = go.AddComponent<DecalProjector>();
            projector.material = material;
            projector.size = new Vector3(size.x, size.y, depth);
            projector.pivot = new Vector3(0f, 0f, depth * 0.5f);
            projector.uvScale = new Vector2(0.5f, 0.5f);
            projector.uvBias = new Vector2((int)cell % 2 * 0.5f, (int)cell / 2 * 0.5f);
            projector.fadeFactor = opacity;
            projector.drawDistance = 40f;
            // Solo superficies de cara al proyector: no "mancha" los laterales de patas, vigas o regletas.
            projector.startAngleFade = 60f;
            projector.endAngleFade = 85f;
        }

        private static Material DecalMaterial(Texture2D atlas)
        {
            const string path = InstitutoPalette.Folder + "/M_Decal_Desgaste.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Shader Graphs/Decal");
                if (shader == null)
                {
                    Debug.LogError("[Instituto] No se encuentra el shader 'Shader Graphs/Decal' de URP. Se omite el desgaste.");
                    return null;
                }
                material = new Material(shader);
                EnsureFolder(InstitutoPalette.Folder);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("Base_Map", atlas);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        // =====================================================================
        // Polvo en la luz
        // =====================================================================

        private static void BuildDust(Transform parent, Material mote, Material haze)
        {
            foreach (var flicker in UnityEngine.Object.FindObjectsByType<FluorescentFlicker>(FindObjectsSortMode.InstanceID))
            {
                if (flicker.CurrentMode == FluorescentFlicker.Mode.Dead) continue; // Sin luz no se ve el polvo.

                // F1 está sobre el tablón: menos motas y sin neblina, para no restar legibilidad a los folios.
                bool overMenu = flicker.name.StartsWith("F1_");
                var apex = flicker.transform.position + new Vector3(0f, -0.08f, 0f);

                // Cono de luz bajo el tubo: denso arriba y abriéndose hacia el suelo, como el haz de una lámpara.
                // Tamaño mínimo ~1 cm: con Render Scale 0,6 una mota más pequeña ocupa menos de un píxel y no se ve.
                // Disimulado (petición del equipo): pocas motas que se descubren al fijarse, no una nevada.
                var motes = Dust($"Polvo_{flicker.name}", parent, apex, s => Cone(s, 0.45f, 28f, 2.3f), overMenu ? 20 : 60,
                    overMenu ? new Vector2(0.007f, 0.012f) : new Vector2(0.008f, 0.016f), new Vector2(10f, 16f), mote, 0.04f, false);
                SetRef(motes.GetComponent<LightDust>(), "flicker", flicker);

                if (overMenu) continue;
                var mist = Dust($"Neblina_{flicker.name}", motes.transform, apex, s => Cone(s, 0.35f, 24f, 2.0f), 12,
                    new Vector2(0.7f, 1.2f), new Vector2(14f, 20f), haze, 0.02f, true);
                SetRef(mist.GetComponent<LightDust>(), "flicker", flicker);
            }

            // El haz del proyector del aula: el clásico polvo flotando delante de la pantalla.
            var projectorLight = GameObject.Find("Aula_LuzProyector")?.GetComponent<Light>();
            if (projectorLight != null)
            {
                var motes = Dust("Polvo_Proyector", parent, projectorLight.transform.position, s => Box(s, new Vector3(1.8f, 1.2f, 1.0f)), 25,
                    new Vector2(0.006f, 0.013f), new Vector2(10f, 16f), mote, 0.03f, false);
                SetRef(motes.GetComponent<LightDust>(), "sourceLight", projectorLight);
                SetFloat(motes.GetComponent<LightDust>(), "referenceIntensity", projectorLight.intensity);
            }
        }

        private static void Cone(ParticleSystem.ShapeModule shape, float radius, float angle, float length)
        {
            shape.shapeType = ParticleSystemShapeType.ConeVolume;
            shape.rotation = new Vector3(90f, 0f, 0f); // El eje del cono (+Z) apunta hacia abajo.
            shape.radius = radius;
            shape.angle = angle;
            shape.length = length;
        }

        private static void Box(ParticleSystem.ShapeModule shape, Vector3 size)
        {
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
        }

        private static ParticleSystem Dust(string name, Transform parent, Vector3 position, Action<ParticleSystem.ShapeModule> setShape,
            int maxParticles, Vector2 size, Vector2 lifetime, Material material, float noise, bool isHaze)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.useUnscaledTime = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startRotation = isHaze ? new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f) : new ParticleSystem.MinMaxCurve(0f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.35f), Color.white);
            main.gravityModifier = 0f;

            var emission = ps.emission;
            emission.rateOverTime = maxParticles / ((lifetime.x + lifetime.y) * 0.5f);

            var shape = ps.shape;
            shape.enabled = true;
            setShape(shape);

            // Deriva lenta: el polvo flota y va posándose.
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.003f, 0.003f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.006f, 0.002f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.003f, 0.003f);

            var turbulence = ps.noise;
            turbulence.enabled = true;
            turbulence.strength = noise;
            turbulence.frequency = 0.3f;
            turbulence.scrollSpeed = 0.05f;
            turbulence.octaveCount = 2;
            turbulence.damping = true;

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;

            if (isHaze)
            {
                var rotation = ps.rotationOverLifetime;
                rotation.enabled = true;
                rotation.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = isHaze ? 2f : 0.012f; // Una mota pegada a la cámara no tapa media pantalla.

            go.AddComponent<LightDust>();
            return ps;
        }

        private static Material ParticleMaterial(string name, Texture2D texture, Color color)
        {
            string path = $"{InstitutoPalette.Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                EnsureFolder(InstitutoPalette.Folder);
                AssetDatabase.CreateAsset(material, path);
            }

            // Aditivo y sin iluminación: el polvo solo "brilla" porque está dentro de la luz (LightDust lo apaga con ella).
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f); // Additive
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        // =====================================================================
        // Texturas procedurales
        // =====================================================================

        private static Color DecalAtlasPixel(float u, float v)
        {
            int cx = u < 0.5f ? 0 : 1, cy = v < 0.5f ? 0 : 1;
            float lu = u * 2f - cx, lv = v * 2f - cy;
            var cell = (Cell)(cy * 2 + cx);

            // Borde de cada celda transparente: el filtrado nunca mezcla una celda con su vecina.
            float edge = Smooth(Mathf.Min(Mathf.Min(lu, 1f - lu), Mathf.Min(lv, 1f - lv)) / 0.08f);
            Color c;
            switch (cell)
            {
                case Cell.Humedad: c = Humedad(lu, lv); break;
                case Cell.Mugre: c = Mugre(lu, lv); break;
                case Cell.Roces: c = Roces(lu, lv); break;
                default: c = Desconchado(lu, lv); break;
            }
            c.a *= edge;
            return c;
        }

        /// <summary>Mancha de agua: interior pálido y cerco más oscuro donde se secó el borde.</summary>
        private static Color Humedad(float u, float v)
        {
            float px = (u - 0.5f) * 2f, py = (v - 0.5f) * 2f;
            float angle = Mathf.Atan2(py, px);
            float radius = 0.62f + 0.5f * (Fbm(Mathf.Cos(angle) * 1.5f + 3f, Mathf.Sin(angle) * 1.5f + 3f, 3) - 0.5f);
            float d = Mathf.Sqrt(px * px + py * py) + (Fbm(u * 4f, v * 4f, 3) - 0.5f) * 0.25f;
            float x = d / radius;

            float inside = x < 1f ? 0.3f + 0.3f * Fbm(u * 6f + 10f, v * 6f + 10f, 3) : 0f;
            float ring = Gauss(x - 0.97f, 0.06f) * 0.85f + Gauss(x - 0.78f, 0.04f) * 0.35f;
            float a = Mathf.Clamp01(inside + ring);
            var color = Color.Lerp(Hex(0x8A7B58), Hex(0x564730), ring / (inside + ring + 1e-4f));
            return new Color(color.r, color.g, color.b, a);
        }

        /// <summary>Suciedad de suelo: mancha difusa y moteada.</summary>
        private static Color Mugre(float u, float v)
        {
            float px = (u - 0.5f) * 2f, py = (v - 0.5f) * 2f;
            float d = Mathf.Sqrt(px * px + py * py) + (Fbm(u * 3f + 20f, v * 3f + 20f, 3) - 0.5f) * 0.5f;
            float body = Mathf.Pow(Smooth(1f - d), 1.5f);
            float speck = Fbm(u * 24f, v * 24f, 2);
            float a = Mathf.Clamp01(body * (0.55f + 0.6f * speck));
            var color = Color.Lerp(Hex(0x2F2C28), Hex(0x3D372E), speck);
            return new Color(color.r, color.g, color.b, a);
        }

        private static readonly Vector4[] Streaks = CreateStreaks();

        private static Vector4[] CreateStreaks()
        {
            var rng = new System.Random(1129);
            var streaks = new Vector4[9];
            for (int i = 0; i < streaks.Length; i++)
            {
                float angle = (float)(rng.NextDouble() * 50.0 - 25.0) * Mathf.Deg2Rad;
                float length = 0.2f + (float)rng.NextDouble() * 0.4f;
                float sx = 0.15f + (float)rng.NextDouble() * 0.5f, sy = 0.15f + (float)rng.NextDouble() * 0.7f;
                streaks[i] = new Vector4(sx, sy, sx + Mathf.Cos(angle) * length, sy + Mathf.Sin(angle) * length);
            }
            return streaks;
        }

        /// <summary>Marcas de goma de sillas arrastradas.</summary>
        private static Color Roces(float u, float v)
        {
            float a = 0f;
            for (int i = 0; i < Streaks.Length; i++)
            {
                var s = Streaks[i];
                var p = new Vector2(u, v);
                var a0 = new Vector2(s.x, s.y);
                var ab = new Vector2(s.z, s.w) - a0;
                float t = Mathf.Clamp01(Vector2.Dot(p - a0, ab) / ab.sqrMagnitude);
                float dist = Vector2.Distance(p, a0 + ab * t);
                // Anchura en UV de celda: con decals de ~1 m son 1,5–3 cm, visibles con Render Scale 0,6.
                float width = 0.015f + 0.015f * ((i * 37) % 5) / 4f;
                float strength = 0.6f + 0.3f * ((i * 13) % 4) / 3f;
                a = Mathf.Max(a, Gauss(dist, width) * strength * Mathf.Sin(t * Mathf.PI));
            }
            a *= 0.7f + 0.3f * Fbm(u * 12f, v * 12f, 2);
            var color = Hex(0x1F1D1B);
            return new Color(color.r, color.g, color.b, a);
        }

        /// <summary>Pintura levantada: calvas de yeso claro con el borde oscuro de la capa rota.</summary>
        private static Color Desconchado(float u, float v)
        {
            float px = (u - 0.5f) * 2f, py = (v - 0.5f) * 2f;
            float mask = Smooth(1f - Mathf.Sqrt(px * px + py * py) * 0.95f);
            float n = Fbm(u * 5f + 50f, v * 5f + 50f, 4) + (mask - 1f) * 0.4f;
            float edge = Gauss(n - 0.5f, 0.012f);

            var plaster = Hex(0xBDB5A5);
            var crack = Hex(0x3F3B35);
            if (n > 0.5f)
            {
                var c = Color.Lerp(plaster, crack, edge);
                return new Color(c.r, c.g, c.b, 0.9f);
            }
            return new Color(crack.r, crack.g, crack.b, edge * 0.7f);
        }

        private static Color MotePixel(float u, float v)
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            return new Color(1f, 1f, 1f, Mathf.Pow(Smooth(1f - d), 2f));
        }

        private static Color HazePixel(float u, float v)
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2f) * (0.6f + 0.4f * Fbm(u * 3f, v * 3f, 3));
            return new Color(1f, 1f, 1f, a);
        }

        private static float Fbm(float x, float y, int octaves)
        {
            float sum = 0f, norm = 0f, amplitude = 0.5f, frequency = 1f;
            for (int o = 0; o < octaves; o++)
            {
                sum += amplitude * Mathf.PerlinNoise(x * frequency + o * 31.7f, y * frequency + o * 17.3f);
                norm += amplitude;
                amplitude *= 0.5f;
                frequency *= 2f;
            }
            return sum / norm;
        }

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        private static float Gauss(float x, float width) => Mathf.Exp(-(x * x) / (width * width));

        private static Color Hex(int rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);

        private static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
    }
}
