using System.Collections.Generic;
using UnityEngine;

namespace Lacetania.Roulette
{
    // Only the room is dimmed. The muzzle and defibrillator keep their own cues.
    internal sealed class RoomLighting
    {
        private readonly List<(Light Light, float Intensity, bool CharacterFill)> sources = new();
        private readonly LampFlicker[] lamps;
        private readonly Color sky, equator, ground;
        private readonly float reflection;

        public RoomLighting()
        {
            lamps = Object.FindObjectsByType<LampFlicker>(FindObjectsSortMode.None);
            var room = GameObject.Find("Aula_Profesores_Referencia");
            foreach (var source in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (System.Array.Exists(lamps, lamp => lamp.source == source)) continue;
                bool fill = source.name.StartsWith("Relleno_partida_");
                if (fill || (room != null && source.transform.IsChildOf(room.transform)))
                    sources.Add((source, source.intensity, fill));
            }
            sky = RenderSettings.ambientSkyColor;
            equator = RenderSettings.ambientEquatorColor;
            ground = RenderSettings.ambientGroundColor;
            reflection = RenderSettings.reflectionIntensity;
        }

        public float Level { get; private set; } = 1f;

        public void SetLevel(float level)
        {
            Level = level;
            foreach (var source in sources)
                if (source.Light != null)
                    source.Light.intensity = source.Intensity * (source.CharacterFill ? Mathf.Lerp(.50f, 1, level) : level);
            foreach (var lamp in lamps)
                if (lamp != null) lamp.SetSceneLevel(level);
            RenderSettings.ambientSkyColor = sky * level;
            RenderSettings.ambientEquatorColor = equator * level;
            RenderSettings.ambientGroundColor = ground * level;
            RenderSettings.reflectionIntensity = reflection * level;
        }
    }
}
