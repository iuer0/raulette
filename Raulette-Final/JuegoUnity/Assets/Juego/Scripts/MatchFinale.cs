using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lacetania.Roulette
{
    public sealed class MatchFinale : IDisposable
    {
        public const int RendererIndex = 1;
        private readonly float started = Time.unscaledTime;
        private readonly string winner;
        private readonly Volume volume;
        private readonly VolumeProfile profile;
        private readonly ColorAdjustments monochrome;
        private readonly UniversalAdditionalCameraData cameraData;
        private readonly bool previousPostProcessing;
        private readonly LayerMask previousVolumeMask;
        private GUIStyle label, button;
        private float Fade => Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.unscaledTime - started) / .45f));

        public MatchFinale(Camera camera, MatchState match)
        {
            winner = "GANADOR  ·  " + CharacterSession.NameForSeat(match.winner).ToUpperInvariant();
            if (camera == null) return;

            cameraData = camera.GetUniversalAdditionalCameraData();
            previousPostProcessing = cameraData.renderPostProcessing;
            previousVolumeMask = cameraData.volumeLayerMask;
            volume = camera.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100;
            volume.weight = 0;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            monochrome = profile.Add<ColorAdjustments>();
            monochrome.saturation.Override(-100f);
            monochrome.contrast.Override(10f);
            volume.sharedProfile = profile;
            cameraData.volumeLayerMask |= 1 << camera.gameObject.layer;
            cameraData.SetRenderer(RendererIndex);
            cameraData.renderPostProcessing = true;
        }

        public void Update()
        {
            if (volume != null && volume.weight < 1) volume.weight = Fade;
        }

        public void Draw(Action replay, Action exit)
        {
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter, fontSize = 16, fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.white }
                };
                button = new GUIStyle(label) { fontSize = 20, hover = { textColor = Color.white }, active = { textColor = Color.white } };
            }
            Color previous = GUI.color;
            GUI.color = new Color(1, 1, 1, Fade);
            var winnerRect = new Rect(1006, 48, 226, 38);
            Fill(winnerRect, new Color(0, 0, 0, .72f));
            Fill(new Rect(winnerRect.xMax - 2, winnerRect.y, 2, winnerRect.height), new Color(.78f, .78f, .78f));
            GUI.Label(winnerRect, winner, label);
            bool again = DrawButton(new Rect(48, 628, 224, 48), "Seguir jugando");
            bool leave = DrawButton(new Rect(1008, 628, 224, 48), "Salir");
            GUI.color = previous;
            if (again) replay();
            else if (leave) exit();
        }

        private bool DrawButton(Rect rect, string text)
        {
            bool hovered = rect.Contains(Event.current.mousePosition);
            Fill(rect, hovered ? MenuArt.Paper : new Color(.045f,.05f,.045f));
            Fill(new Rect(rect.x,rect.y,3,rect.height),MenuArt.Red);
            Color ink=hovered?new Color(.07f,.06f,.05f):MenuArt.Paper;
            button.normal.textColor=button.hover.textColor=button.active.textColor=ink;
            return GUI.Button(rect, text, button);
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = previous * color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public void Dispose()
        {
            if (profile == null) return;
            if (volume != null) volume.enabled = false;
            if (cameraData != null)
            {
                cameraData.SetRenderer(TableCameraRig.RetroRendererIndex);
                cameraData.renderPostProcessing = previousPostProcessing;
                cameraData.volumeLayerMask = previousVolumeMask;
            }
            UnityEngine.Object.Destroy(volume);
            UnityEngine.Object.Destroy(monochrome);
            UnityEngine.Object.Destroy(profile);
        }
    }
}
