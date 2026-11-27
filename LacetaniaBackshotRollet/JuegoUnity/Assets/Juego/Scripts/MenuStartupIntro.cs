using System;
using System.Collections.Generic;
using SemestreFinal.Lighting;
using SemestreFinal.Menu;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lacetania.Roulette
{
    internal sealed class MenuStartupIntro : IDisposable
    {
        private static bool consumed;
        internal const float Duration = 5.2f;
        private readonly MenuCameraRig rig;
        private readonly Pose home, start;
        private readonly MenuController controller;
        private readonly FluorescentFlicker[] lamps;
        private readonly List<(Light light, float intensity)> lights = new();
        private readonly AudioSource hum;
        private readonly AudioClip humClip;
        private float elapsed, skipHold, finishTime, finishFade, finishMusic, finishLight;
        private Pose finishPose;
        private bool finishing;
        public bool Running { get; private set; }
        public float MusicGain { get; private set; }
        internal float BlackOpacity { get; private set; } = 1;
        internal float SkipProgress => skipHold;
        private float roomGain, mainGain, finishMain;
        private GUIStyle hint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() => consumed = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CheckInitialScene()
        {
            // Opening Juego directly in the editor must not introduce an intro
            // later when returning from that match to the menu.
            if (SceneManager.GetActiveScene().name != "MainMenu") consumed = true;
        }

        public static MenuStartupIntro Begin(MenuController controller, Transform owner)
        {
            if (consumed) return null;
            consumed = true;
            var rig = UnityEngine.Object.FindFirstObjectByType<MenuCameraRig>();
            return rig != null ? new MenuStartupIntro(controller, rig, owner) : null;
        }

        private MenuStartupIntro(MenuController controller, MenuCameraRig rig, Transform owner)
        {
            this.controller = controller;
            this.rig = rig;
            home = rig.HomePose;
            Vector3 from = home.position + new Vector3(.35f, .04f, -1.45f);
            Vector3 look = home.position + home.rotation * Vector3.forward * 6;
            start = new Pose(from, Quaternion.LookRotation(look - from));
            lamps = UnityEngine.Object.FindObjectsByType<FluorescentFlicker>(FindObjectsSortMode.None);
            foreach (var source in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                bool controlled = false;
                foreach (var lamp in lamps) controlled |= lamp.Controls(source);
                if (!controlled) lights.Add((source, source.intensity));
            }
            hum = owner.gameObject.AddComponent<AudioSource>();
            hum.playOnAwake = false;
            hum.loop = false;
            hum.clip = humClip = CreateHum();
            hum.volume = 0;
            hum.Play();
            Running = true;
            controller.InputBlocked = true;
            rig.IntroductionPose(start);
            SetRoom(0, 0);
        }

        public void Advance(float dt, bool skipHeld)
        {
            if (!Running) return;
            dt = Mathf.Min(dt, .1f);
            elapsed += dt;
            if (!finishing)
            {
                skipHold = skipHeld ? Mathf.Clamp01(skipHold + dt) : 0;
                float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.85f, Duration, elapsed));
                rig.IntroductionPose(new Pose(Vector3.Lerp(start.position, home.position, travel),
                    Quaternion.Slerp(start.rotation, home.rotation, travel)));
                BlackOpacity = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.65f, 1.9f, elapsed));
                MusicGain = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3.25f, Duration, elapsed));
                roomGain = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.7f, 4.9f, elapsed));
                float attempt = elapsed >= .65f && elapsed < 1.2f ?
                    Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.65f, 1.2f, elapsed)) * .18f : 0;
                float main = Mathf.Max(attempt, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.25f, 3.6f, elapsed)));
                SetRoom(roomGain, main);
                if (skipHold >= 1)
                {
                    finishing = true;
                    finishTime = elapsed;
                    finishPose = new Pose(rig.transform.position, rig.transform.rotation);
                    finishFade = BlackOpacity;
                    finishMusic = MusicGain;
                    finishLight = roomGain;
                    finishMain = mainGain;
                }
                else if (elapsed >= Duration) Finish();
            }
            else
            {
                float blend = Mathf.SmoothStep(0, 1, (elapsed - finishTime) / .55f);
                rig.IntroductionPose(new Pose(Vector3.Lerp(finishPose.position, home.position, blend),
                    Quaternion.Slerp(finishPose.rotation, home.rotation, blend)));
                BlackOpacity = Mathf.Lerp(finishFade, 0, blend);
                MusicGain = Mathf.Lerp(finishMusic, 1, blend);
                float gain = Mathf.Lerp(finishLight, 1, blend);
                SetRoom(gain, Mathf.Lerp(finishMain, 1, blend));
                if (blend >= 1) Finish();
            }
            if (hum != null)
                hum.volume = GamePreferences.Effects * .13f * Mathf.SmoothStep(0, 1, elapsed / .7f) * (1 - MusicGain);
        }

        private void SetRoom(float gain, float main)
        {
            mainGain = main;
            foreach (var entry in lights)
                if (entry.light != null) entry.light.intensity = entry.intensity * gain;
            foreach (var lamp in lamps)
                if (lamp != null)
                    lamp.SetIntroductionLevel(lamp.IntroductionBaseline * (lamp.name.StartsWith("F1_") ? main : gain));
        }

        private void Finish()
        {
            if (!Running) return;
            SetRoom(1, 1);
            foreach (var lamp in lamps) if (lamp != null) lamp.SetIntroductionLevel(-1);
            if (rig != null) rig.FinishIntroduction();
            if (controller != null) controller.InputBlocked = false;
            MusicGain = 1;
            BlackOpacity = 0;
            Running = false;
            if (hum != null) { hum.Stop(); UnityEngine.Object.Destroy(hum); }
            if (humClip != null) UnityEngine.Object.Destroy(humClip);
        }

        public void Draw()
        {
            if (!Running) return;
            var previous = GUI.color;
            GUI.color = new Color(0, 0, 0, BlackOpacity);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            hint ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight };
            hint.fontSize = Mathf.RoundToInt(13 * scale);
            hint.normal.textColor = new Color(.72f, .70f, .61f);
            GUI.color = new Color(1, 1, 1, (1 - BlackOpacity) * (finishing ? 0 : .85f));
            GUI.Label(new Rect(Screen.width - 356 * scale, Screen.height - 64 * scale, 320 * scale, 24 * scale),
                "MANTÉN ESPACIO PARA SALTAR", hint);
            GUI.color = new Color(.25f, .28f, .25f, (1 - BlackOpacity) * .8f);
            var track = new Rect(Screen.width - 196 * scale, Screen.height - 31 * scale, 160 * scale, 2 * scale);
            GUI.DrawTexture(track, Texture2D.whiteTexture);
            GUI.color = new Color(.84f, .79f, .66f, 1 - BlackOpacity);
            GUI.DrawTexture(new Rect(track.x, track.y, track.width * skipHold, track.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static AudioClip CreateHum()
        {
            const int rate = 22050;
            var data = new float[rate * 6];
            var random = new System.Random(1129);
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                data[i] = .30f * Mathf.Sin(2 * Mathf.PI * 50 * t) + .10f * Mathf.Sin(2 * Mathf.PI * 100 * t) +
                    ((float)random.NextDouble() - .5f) * .026f;
            }
            var clip = AudioClip.Create("Instalación eléctrica · intro", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Dispose() => Finish();
    }
}
