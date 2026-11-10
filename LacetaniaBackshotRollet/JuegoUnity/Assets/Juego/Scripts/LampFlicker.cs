using UnityEngine;

namespace Lacetania.Roulette
{
    public sealed class LampFlicker : MonoBehaviour
    {
        public Light source;
        public Renderer[] tubes;
        private float originalIntensity, nextDip, dipStart = -100f;
        private Color[] emission;
        private MaterialPropertyBlock block;
        private readonly System.Random random = new System.Random();

        private void Awake()
        {
            originalIntensity = source.intensity;
            block = new MaterialPropertyBlock();
            emission = new Color[tubes.Length];
            for (int i = 0; i < tubes.Length; i++)
                emission[i] = tubes[i].sharedMaterial.GetColor("_EmissionColor");
            nextDip = Time.time + 8f + (float)random.NextDouble() * 7f;
        }

        private void Update()
        {
            if (Time.time >= nextDip)
            {
                dipStart = Time.time;
                nextDip = Time.time + 12f + (float)random.NextDouble() * 11f;
            }
            float intensity = .96f + .04f * Mathf.PerlinNoise(Time.time * 1.7f, 4.2f);
            float age = Time.time - dipStart;
            if (age < .24f) intensity *= 1f - .47f * Mathf.Sin(Mathf.PI * age / .24f);
            source.intensity = originalIntensity * intensity;
            for (int i = 0; i < tubes.Length; i++)
            {
                tubes[i].GetPropertyBlock(block);
                block.SetColor("_EmissionColor", emission[i] * intensity);
                tubes[i].SetPropertyBlock(block);
            }
        }
    }
}
