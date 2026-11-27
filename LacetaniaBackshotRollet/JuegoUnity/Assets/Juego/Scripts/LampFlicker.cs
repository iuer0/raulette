using UnityEngine;

namespace Lacetania.Roulette
{
    public sealed class LampFlicker : MonoBehaviour
    {
        private const float RiseTime = .16f;
        private const float PulseTime = .56f;
        private static float nextRoomPulse;
        public Light source;
        public Renderer[] tubes;
        private float originalIntensity, nextFlash, flashStart = -100f;
        private float sceneLevel = 1f, flickerLevel;
        private Color[] emission;
        private MaterialPropertyBlock block;
        private readonly System.Random random = new System.Random();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRoomPulse() => nextRoomPulse = 0f;

        private void Awake()
        {
            originalIntensity = source.intensity;
            source.range = Mathf.Min(source.range, 2.65f);
            block = new MaterialPropertyBlock();
            emission = new Color[tubes.Length];
            for (int i = 0; i < tubes.Length; i++)
                emission[i] = tubes[i].sharedMaterial.GetColor("_EmissionColor");
            nextFlash = Time.time + 7f + (float)random.NextDouble() * 17f;
            ApplyLevel();
        }

        private void Update()
        {
            if (Time.time >= nextFlash)
            {
                if (Time.time >= nextRoomPulse && sceneLevel > .8f)
                {
                    flashStart = Time.time;
                    nextRoomPulse = Time.time + 3.5f;
                    nextFlash = Time.time + 18f + (float)random.NextDouble() * 25f;
                }
                else
                {
                    nextFlash = Mathf.Max(Time.time + 2f, nextRoomPulse) + 1f + (float)random.NextDouble() * 5f;
                }
            }
            float age = Time.time - flashStart;
            float pulse = age < RiseTime
                ? Mathf.SmoothStep(0f, 1f, age / RiseTime)
                : 1f - Mathf.SmoothStep(0f, 1f, (age - RiseTime) / (PulseTime - RiseTime));
            if (pulse != flickerLevel)
            {
                flickerLevel = pulse;
                ApplyLevel();
            }
        }

        public void SetSceneLevel(float level)
        {
            sceneLevel = level;
            ApplyLevel();
        }

        private void ApplyLevel()
        {
            float intensity = sceneLevel * flickerLevel;
            source.intensity = originalIntensity * intensity * .52f;
            source.enabled = intensity > 0;
            for (int i = 0; i < tubes.Length; i++)
            {
                tubes[i].GetPropertyBlock(block);
                block.SetColor("_EmissionColor", emission[i] * (intensity * .60f));
                tubes[i].SetPropertyBlock(block);
            }
        }
    }
}
