// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static SemestreFinal.Editor.InstitutoEditorUtils;

namespace SemestreFinal.Editor
{
    /// <summary>
    /// Texturas procedurales del instituto (sección H.3): pequeñas, en escala de grises y repetibles sin costuras.
    /// El color lo pone siempre el material (paleta); la textura solo añade variación, juntas y relieve.
    /// </summary>
    /// <remarks>
    /// Semillas fijas: el resultado es siempre el mismo. Normal maps solo en baldosa, piedra y fieltro (H.6).
    /// Para sustituirlas por texturas pintadas basta con reemplazar los PNG conservando el nombre.
    /// </remarks>
    internal static class InstitutoTextures
    {
        public const string Folder = "Assets/SemestreFinal/Art/Textures";

        /// <summary>Textura de detalle de un material y cuántos metros cubre una repetición.</summary>
        public readonly struct Detail
        {
            public readonly Texture2D Albedo;
            public readonly Texture2D Normal;
            public readonly float NormalStrength;
            public readonly float Meters;

            public Detail(Texture2D albedo, Texture2D normal, float normalStrength, float meters)
            {
                Albedo = albedo;
                Normal = normal;
                NormalStrength = normalStrength;
                Meters = meters;
            }
        }

        private static readonly Dictionary<string, Detail> Cache = new Dictionary<string, Detail>();

        public static void ClearCache() => Cache.Clear();

        // Repetición en metros: 128 px/m en arquitectura y 256 px/m en props cercanos (H.4).
        public static Detail Baldosa => Get("Baldosa", 256, 2.0f, BaldosaAlbedo, BaldosaHeight, 1.0f);
        public static Detail BaldosaPasillo => Get("Baldosa", 256, 1.2f, BaldosaAlbedo, BaldosaHeight, 1.0f);
        public static Detail Techo => Get("Techo_Placas", 256, 1.2f, TechoAlbedo);
        public static Detail Gotele => Get("Gotele", 256, 1.0f, GoteleAlbedo);
        public static Detail Plastico => Get("Plastico", 128, 0.5f, PlasticoAlbedo);
        public static Detail Madera => Get("Madera", 256, 1.0f, MaderaAlbedo);
        public static Detail Piedra => Get("Piedra_Chapado", 256, 1.2f, PiedraAlbedo, PiedraHeight, 1.0f);
        public static Detail Fieltro => Get("Fieltro", 128, 0.5f, FieltroAlbedo, FieltroHeight, 0.4f);
        public static Detail Carton => Get("Carton", 128, 0.5f, CartonAlbedo);
        public static Detail Terrazo => Get("Terrazo", 256, 1.0f, TerrazoAlbedo);
        public static Detail Corcho => Get("Corcho", 128, 0.5f, CorchoAlbedo);
        public static Detail TechoLosas => Get("Techo_Placas", 256, 2.4f, TechoAlbedo); // Losas de 1,2 m (aula de profesores).

        // Terrazo: suelo continuo moteado con piedrecitas claras y oscuras de varios tamaños (sin juntas).
        private static float TerrazoAlbedo(float u, float v)
        {
            float mottle = (Fbm(u * 4f, v * 4f, 4, 2) - 0.5f) * 0.06f;
            float darkChips = PNoise(u * 96f, v * 96f, 96) > 0.8f ? -0.22f : 0f;
            float lightChips = PNoise(u * 64f + 9f, v * 64f + 9f, 64) > 0.82f ? 0.06f : 0f;
            float grit = (PNoise(u * 200f, v * 200f, 200) - 0.5f) * 0.08f;
            return 0.9f + mottle + darkChips + lightChips + grit;
        }

        private static float CorchoAlbedo(float u, float v)
        {
            float granules = Fbm(u * 48f, v * 48f, 48, 3);
            float pits = PNoise(u * 96f, v * 96f, 96) > 0.85f ? -0.2f : 0f;
            return 0.8f + (granules - 0.5f) * 0.35f + pits;
        }

        private static Detail Get(string name, int size, float meters, Func<float, float, float> albedo,
            Func<float, float, float> height = null, float normalStrength = 0f)
        {
            string key = $"{name}_{meters}";
            if (Cache.TryGetValue(key, out var cached) && cached.Albedo != null) return cached;

            // La misma textura puede servir a varios materiales con distinta escala (baldosa de sala y de pasillo).
            Detail existing = default;
            foreach (var d in Cache.Values)
                if (d.Albedo != null && d.Albedo.name == $"T_{name}_D") { existing = d; break; }

            var albedoTex = existing.Albedo ?? Generate($"{Folder}/T_{name}_D.png", size, true,
                (u, v) => { float g = albedo(u, v); return new Color(g, g, g, 1f); });
            Texture2D normalTex = existing.Normal;
            if (normalTex == null && height != null)
                normalTex = GenerateNormal($"{Folder}/T_{name}_N.png", size, height, normalStrength);

            var detail = new Detail(albedoTex, normalTex, normalStrength, meters);
            Cache[key] = detail;
            return detail;
        }

        // =====================================================================
        // Diseños (u, v en [0, 1), todos repetibles)
        // =====================================================================

        // Baldosa: 4×4 piezas por repetición, junta de cemento y ligera variación de tono por pieza.
        private const int TilesPerTexture = 4;

        private static float BaldosaAlbedo(float u, float v)
        {
            Cellular(u, v, TilesPerTexture, TilesPerTexture, out int ix, out int iy, out float fx, out float fy);
            float grout = Grout(fx, fy, 0.022f);
            float tone = 0.93f + 0.07f * Hash01(ix, iy, 11);
            float speckle = (PNoise(u * 64f, v * 64f, 64) - 0.5f) * 0.05f;
            float terrazzo = PNoise(u * 128f, v * 128f, 128) > 0.78f ? -0.08f : 0f;
            float tile = tone + speckle + terrazzo;
            return Mathf.Lerp(tile, 0.62f + 0.06f * PNoise(u * 32f, v * 32f, 32), grout);
        }

        private static float BaldosaHeight(float u, float v)
        {
            Cellular(u, v, TilesPerTexture, TilesPerTexture, out _, out _, out float fx, out float fy);
            return 1f - Grout(fx, fy, 0.03f);
        }

        // Techo: placas de 60 cm con perfil en T y perforación acústica. Alguna placa más amarillenta (vieja).
        private static float TechoAlbedo(float u, float v)
        {
            Cellular(u, v, 2, 2, out int ix, out int iy, out float fx, out float fy);
            float frame = Grout(fx, fy, 0.025f);
            float panel = 0.95f - 0.06f * Hash01(ix, iy, 23);
            int dx = Mathf.FloorToInt(u * 256f) % 8, dy = Mathf.FloorToInt(v * 256f) % 8;
            float jitter = Hash01(Mathf.FloorToInt(u * 32f), Mathf.FloorToInt(v * 32f), 5);
            float hole = dx == 3 && dy == 3 && jitter > 0.25f ? -0.14f : 0f;
            float stain = (PNoise(u * 4f, v * 4f, 4) - 0.5f) * 0.06f;
            return Mathf.Lerp(panel + hole + stain, 0.7f, frame);
        }

        // Gotelé: gotas de pintura en relieve, solo sombreadas en el albedo (sin normal map, H.6).
        private static float GoteleAlbedo(float u, float v)
        {
            float blobs = Fbm(u * 24f, v * 24f, 24, 2);
            float drop = Smooth((blobs - 0.55f) / 0.12f);
            float shade = (PNoise(u * 24f + 0.15f, v * 24f + 0.15f, 24) - 0.5f) * 0.05f;
            return 0.94f + drop * 0.05f - shade;
        }

        // Plástico: piel de naranja muy fina y algún arañazo claro.
        private static float PlasticoAlbedo(float u, float v)
        {
            float peel = (Fbm(u * 32f, v * 32f, 32, 2) - 0.5f) * 0.06f;
            float scratch = 0f;
            for (int i = 0; i < 4; i++)
            {
                // Direcciones enteras: la línea vuelve a encajar en el borde opuesto (sin costuras).
                int kx = 1 + i % 2, ky = i < 2 ? 1 : -2;
                float offset = Hash01(i, 2, 41);
                float d = Mathf.Abs(Mathf.Repeat(u * kx + v * ky + offset, 1f) - 0.5f) / Mathf.Sqrt(kx * kx + ky * ky);
                float along = PNoise(u * 4f + i * 1.3f, v * 4f, 4);
                scratch = Mathf.Max(scratch, Gauss(d, 0.003f) * Smooth((along - 0.62f) / 0.08f));
            }
            return 0.96f + peel + scratch * 0.06f;
        }

        // Madera: veta a lo largo de u, con anillos ondulados y fibra fina.
        private static float MaderaAlbedo(float u, float v)
        {
            float warp = Fbm(u * 2f, v * 4f, 2, 3) * 1.6f;
            float rings = Mathf.Sin((v * 9f + warp) * Mathf.PI * 2f) * 0.5f + 0.5f;
            float fibre = PNoise(u * 4f, v * 128f, 4, 128);
            float knot = Smooth((Fbm(u * 3f, v * 3f, 3, 2) - 0.72f) / 0.08f);
            return 0.8f + rings * 0.1f + (fibre - 0.5f) * 0.1f - knot * 0.12f;
        }

        // Piedra: chapado de piezas de 40×20 cm a matajunta, cada una con su tono.
        private const int StoneColumns = 3, StoneRows = 6;
        private const float StoneAspect = (float)StoneRows / StoneColumns; // Pieza el doble de ancha que de alta.

        private static void Stone(float u, float v, out int ix, out int iy, out float fx, out float fy)
        {
            int row = Mathf.FloorToInt(v * StoneRows);
            float shifted = u + (row % 2) * 0.5f / StoneColumns;
            Cellular(Mathf.Repeat(shifted, 1f), v, StoneColumns, StoneRows, out ix, out iy, out fx, out fy);
        }

        private static float PiedraAlbedo(float u, float v)
        {
            Stone(u, v, out int ix, out int iy, out float fx, out float fy);
            float mortar = Grout(fx, fy, 0.03f, StoneAspect);
            float tone = 0.78f + 0.2f * Hash01(ix, iy, 7);
            float surface = (Fbm(u * 16f, v * 16f, 16, 3) - 0.5f) * 0.18f;
            return Mathf.Lerp(tone + surface, 0.55f, mortar);
        }

        private static float PiedraHeight(float u, float v)
        {
            Stone(u, v, out _, out _, out float fx, out float fy);
            return (1f - Grout(fx, fy, 0.04f, StoneAspect)) * (0.85f + 0.15f * Fbm(u * 16f, v * 16f, 16, 3));
        }

        private static float FieltroAlbedo(float u, float v) => 0.94f + (Fbm(u * 64f, v * 64f, 64, 2) - 0.5f) * 0.1f;

        private static float FieltroHeight(float u, float v) => Fbm(u * 64f, v * 64f, 64, 2);

        private static float CartonAlbedo(float u, float v)
        {
            float fibre = (PNoise(u * 8f, v * 96f, 8, 96) - 0.5f) * 0.08f;
            float blotch = (PNoise(u * 6f, v * 6f, 6) - 0.5f) * 0.08f;
            return 0.93f + fibre + blotch;
        }

        // =====================================================================
        // Utilidades
        // =====================================================================

        private static void Cellular(float u, float v, int columns, int rows, out int ix, out int iy, out float fx, out float fy)
        {
            float x = u * columns, y = v * rows;
            ix = Mathf.FloorToInt(x);
            iy = Mathf.FloorToInt(y);
            fx = x - ix;
            fy = y - iy;
        }

        /// <summary>
        /// 1 en la junta entre piezas y 0 en el centro, con un borde suave de un par de píxeles.
        /// <paramref name="aspect"/> = ancho/alto de la pieza, para que la junta tenga el mismo grosor en ambos ejes.
        /// </summary>
        private static float Grout(float fx, float fy, float width, float aspect = 1f)
        {
            float d = Mathf.Min(Mathf.Min(fx, 1f - fx) * aspect, Mathf.Min(fy, 1f - fy));
            return 1f - Smooth((d - width * 0.5f) / width);
        }

        /// <summary>Ruido de valor periódico: repite cada <paramref name="period"/> unidades, así la textura no tiene costuras.</summary>
        public static float PNoise(float x, float y, int period) => PNoise(x, y, period, period);

        public static float PNoise(float x, float y, int periodX, int periodY)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float tx = Smooth(x - x0), ty = Smooth(y - y0);
            float a = Hash01(Mod(x0, periodX), Mod(y0, periodY), 0);
            float b = Hash01(Mod(x0 + 1, periodX), Mod(y0, periodY), 0);
            float c = Hash01(Mod(x0, periodX), Mod(y0 + 1, periodY), 0);
            float d = Hash01(Mod(x0 + 1, periodX), Mod(y0 + 1, periodY), 0);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        private static float Fbm(float x, float y, int period, int octaves)
        {
            float sum = 0f, norm = 0f, amplitude = 0.5f;
            for (int o = 0; o < octaves; o++)
            {
                int scale = 1 << o;
                sum += amplitude * PNoise(x * scale + o * 7f, y * scale + o * 3f, period * scale);
                norm += amplitude;
                amplitude *= 0.5f;
            }
            return sum / norm;
        }

        private static int Mod(int a, int m) => ((a % m) + m) % m;

        private static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        private static float Gauss(float x, float width) => Mathf.Exp(-(x * x) / (width * width));

        // =====================================================================
        // Escritura e importación
        // =====================================================================

        /// <summary>Genera un PNG, lo importa y devuelve la textura. <paramref name="repeat"/>: Repeat o Clamp.</summary>
        public static Texture2D Generate(string path, int size, bool repeat, Func<float, float, Color> pixel)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = pixel((x + 0.5f) / size, (y + 0.5f) / size);
            return Write(path, size, pixels, repeat, false);
        }

        private static Texture2D GenerateNormal(string path, int size, Func<float, float, float> height, float strength)
        {
            var heights = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    heights[y * size + x] = height((x + 0.5f) / size, (y + 0.5f) / size);

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float l = heights[y * size + Mod(x - 1, size)], r = heights[y * size + Mod(x + 1, size)];
                    float d = heights[Mod(y - 1, size) * size + x], t = heights[Mod(y + 1, size) * size + x];
                    var n = new Vector3((l - r) * strength, (d - t) * strength, 1f).normalized;
                    pixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            return Write(path, size, pixels, true, true);
        }

        private static Texture2D Write(string path, int size, Color[] pixels, bool repeat, bool normalMap)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, normalMap);
            texture.SetPixels(pixels);
            texture.Apply();

            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.alphaIsTransparency = !normalMap && !repeat;
            importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear; // H.3: bilinear, sin anisotrópico.
            importer.anisoLevel = 0;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = size;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
