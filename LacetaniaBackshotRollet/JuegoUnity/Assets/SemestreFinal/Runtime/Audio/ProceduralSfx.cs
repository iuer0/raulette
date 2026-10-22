// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using UnityEngine;

namespace SemestreFinal.Audio
{
    /// <summary>
    /// Sonidos provisionales generados por código para poder probar el menú sin assets de audio.
    /// Sustituir por grabaciones reales (reloj de pared, chincheta) asignándolas en el Inspector.
    /// </summary>
    public static class ProceduralSfx
    {
        private const int SampleRate = 44100;

        /// <summary>"Tic" seco de segundero: ruido + tono agudo con caída muy rápida.</summary>
        public static AudioClip CreateTick() => Create("Tic (procedural)", 0.035f, 2400f, 0.5f, 9f, 0.6f);

        /// <summary>Chincheta arrancada del fieltro: golpe grave y algo más largo.</summary>
        public static AudioClip CreatePinPull() => Create("Chincheta (procedural)", 0.12f, 180f, 0.65f, 6f, 0.7f);

        /// <summary>
        /// Palmada con eco de aula vacía: golpe de ruido filtrado (~1–3 kHz) y unos rebotes en las paredes
        /// que se apagan. <paramref name="variant"/> cambia el ruido para que no suenen todas igual.
        /// </summary>
        public static AudioClip CreateClap(int variant)
        {
            const float seconds = 0.9f;
            int samples = Mathf.CeilToInt(seconds * SampleRate);
            var dry = new float[samples];
            var rng = new System.Random(1129 + variant * 31);

            // Golpe seco: ruido paso banda simple (paso alto + paso bajo de un polo) con caída muy rápida.
            float hp = 0f, lp = 0f, prev = 0f;
            int hitLength = Mathf.CeilToInt(0.06f * SampleRate);
            for (int i = 0; i < hitLength; i++)
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                hp = 0.82f * (hp + noise - prev);
                prev = noise;
                lp += 0.45f * (hp - lp);
                float t = i / (float)SampleRate;
                dry[i] = lp * Mathf.Exp(-t * 70f) * 1.6f;
            }

            // Rebotes (aula de ~5 × 11 m) y una cola de reverberación tenue.
            var data = new float[samples];
            int[] delays = { 0, 2600, 5900, 9800, 15200 };
            float[] gains = { 1f, 0.32f, 0.2f, 0.12f, 0.07f };
            for (int e = 0; e < delays.Length; e++)
                for (int i = 0; i < hitLength && i + delays[e] < samples; i++)
                    data[i + delays[e]] += dry[i] * gains[e];
            for (int i = hitLength; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                data[i] += (float)(rng.NextDouble() * 2.0 - 1.0) * 0.025f * Mathf.Exp(-t * 6f);
            }

            var clip = AudioClip.Create($"Palmada {variant} (procedural)", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip Create(string name, float seconds, float toneHz, float noiseMix, float decay, float gain)
        {
            int samples = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[samples];
            var rng = new System.Random(1129);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float envelope = Mathf.Exp(-t * decay);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float tone = Mathf.Sin(2f * Mathf.PI * toneHz * i / SampleRate);
                data[i] = (noise * noiseMix + tone * (1f - noiseMix)) * envelope * gain;
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
