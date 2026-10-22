// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using System.IO;
using SemestreFinal.Lighting;
using SemestreFinal.Menu;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SemestreFinal.Editor
{
    /// <summary>
    /// Graba un vídeo de demostración del menú (MP4, sin audio) recorriendo y confirmando cada opción.
    /// Uso: Unity.exe -batchmode -projectPath ... -executeMethod SemestreFinal.Editor.InstitutoVideo.Record
    ///      (sin -quit ni -nographics). El vídeo queda en Captures/menu_demo.mp4 del proyecto.
    /// </summary>
    /// <remarks>
    /// Usa el codificador de Unity (UnityEditor.Media.MediaEncoder): no hace falta ffmpeg ni el paquete Recorder.
    /// Graba en tiempo real: el menú se anima con Time.unscaledTime, que Time.captureFramerate no controla,
    /// así que se toma un fotograma cada 1/30 s de ese reloj (y se repite si algún fotograma llega tarde).
    /// </remarks>
    public static class InstitutoVideo
    {
        private const string Key = "SemestreFinal.Video";
        private const string ModeKey = "SemestreFinal.VideoMode";
        private const string ScenePath = "Assets/SemestreFinal/Scenes/MainMenu.unity";
        private const string AulaScenePath = "Assets/SemestreFinal/Scenes/AulaProfesores.unity";

        public static void Record() => Begin("menu", ScenePath);

        /// <summary>Graba la escena de llegada del aula de profesores en Captures/aula_intro.mp4.</summary>
        public static void RecordIntro() => Begin("aula", AulaScenePath);

        /// <summary>Menú → JUGAR → aula (con fundido) en Captures/flujo_juego.mp4.</summary>
        public static void RecordFlow() => Begin("flujo", ScenePath);

        private static void Begin(string mode, string scene)
        {
            SessionState.SetBool(Key, true);
            SessionState.SetString(ModeKey, mode);
            EditorSceneManager.OpenScene(scene);
            EditorApplication.isPlaying = true;
        }

        private static bool IsAula => SessionState.GetString(ModeKey, "menu") == "aula";
        private static bool IsFlow => SessionState.GetString(ModeKey, "menu") == "flujo";

        [InitializeOnLoadMethod]
        private static void Resume()
        {
            if (!SessionState.GetBool(Key, false)) return;
            EditorApplication.update += WaitForPlay;
        }

        private static void WaitForPlay()
        {
            if (!EditorApplication.isPlaying) return;
            if (IsAula ? Camera.main == null : Object.FindAnyObjectByType<MenuController>() == null) return;
            EditorApplication.update -= WaitForPlay;
            SessionState.SetBool(Key, false);
            new GameObject("GrabadorVideo").AddComponent<Recorder>();
        }

        [DefaultExecutionOrder(10000)] // Después de todo lo demás: graba el fotograma ya actualizado.
        private class Recorder : MonoBehaviour
        {
            private const int Fps = 30, Width = 1280, Height = 720;

            private MediaEncoder encoder;
            private RenderTexture target;
            private Texture2D frame;
            private int frameIndex;
            private int nextStep;
            private float startTime;

            private MenuController controller;
            private MenuCameraRig rig;

            // Guion: segundo del vídeo y acción. Al confirmar una opción, la cámara tarda 1 s en llegar.
            private (float time, System.Action<Recorder> action)[] script;

            private void Start()
            {
                startTime = Time.unscaledTime;
                string fileName = "menu_demo.mp4";

                if (IsFlow)
                {
                    DontDestroyOnLoad(gameObject); // Sigue grabando tras cargar el aula.
                    controller = FindAnyObjectByType<MenuController>();
                    script = new (float, System.Action<Recorder>)[]
                    {
                        (1.5f, r => r.controller.Confirm(r.controller.Selected)), // JUGAR (seleccionado al empezar)
                        (2.3f, r => r.snapNext = "flujo_1_fundido"),
                        (5.0f, r => r.snapNext = "flujo_2_aula"),
                        (22.0f, r => r.snapNext = "flujo_3_sentado"),
                        (23.0f, r => r.Finish()),
                    };
                    fileName = "flujo_juego.mp4";
                }
                else if (IsAula)
                {
                    // La escena de llegada empieza al pulsar Play; se reinicia aquí para grabarla desde la puerta.
                    FindAnyObjectByType<SemestreFinal.Gameplay.SeatIntro>()?.Play();
                    // Fotos sueltas para revisar sin ver el vídeo (entrada, pasillo, junto a la silla, sentado).
                    script = new (float, System.Action<Recorder>)[]
                    {
                        (1.5f, r => r.snapNext = "aula_intro_1_aplauso_espaldas"),
                        (4.5f, r => r.snapNext = "aula_intro_2_aplauso_cerca"),
                        (6.2f, r => r.snapNext = "aula_intro_3_giro"),
                        (14.5f, r => r.snapNext = "aula_intro_4_inclinado"),
                        (16.0f, r => r.Finish()),
                    };
                    fileName = "aula_intro.mp4";
                }
                else
                {
                    controller = FindAnyObjectByType<MenuController>();
                    rig = FindAnyObjectByType<MenuCameraRig>();

                    script = new (float, System.Action<Recorder>)[]
                    {
                        (1.5f, r => r.controller.Select(1)),  // AJUSTES
                        (2.7f, r => r.controller.Select(2)),  // CRÉDITOS
                        (3.9f, r => r.controller.Select(3)),  // SALIR
                        (5.1f, r => r.controller.Select(0)),  // JUGAR
                        (6.4f, r => r.controller.Confirm(r.controller.Selected)),
                        (9.4f, r => r.controller.ReturnHome()),
                        (11.2f, r => r.controller.Select(1)),
                        (12.2f, r => r.controller.Confirm(r.controller.Selected)),
                        (15.2f, r => r.controller.ReturnHome()),
                        (17.0f, r => r.controller.Select(2)),
                        (18.0f, r => r.controller.Confirm(r.controller.Selected)),
                        (21.0f, r => r.controller.ReturnHome()),
                        (22.8f, r => r.controller.Select(3)),
                        (23.8f, r => r.Quit()),
                        (26.3f, r => r.Finish()),
                    };
                }

                Directory.CreateDirectory("Captures");
                string path = Path.GetFullPath($"Captures/{fileName}");
                var attributes = new VideoTrackAttributes
                {
                    frameRate = new MediaRational(Fps),
                    width = Width,
                    height = Height,
                    includeAlpha = false,
                    bitRateMode = VideoBitrateMode.High,
                };
                var audio = new AudioTrackAttributes
                {
                    sampleRate = new MediaRational(SampleRate),
                    channelCount = 2,
                    language = "es",
                };
                encoder = new MediaEncoder(path, attributes, audio);
                SemestreFinal.Audio.ClapSound.Played += OnClap;
                target = new RenderTexture(Width, Height, 24);
                frame = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                Debug.Log($"[Instituto] Grabando vídeo en {path}");
            }

            /// <summary>
            /// SALIR sin cerrar el modo Play (que cortaría la grabación): mismo gesto que el menú,
            /// mirar la señal de salida y apagar F2, pero dejando unos segundos al final.
            /// </summary>
            private void Quit()
            {
                var option = controller.Selected;
                option.Confirm();
                if (option.CameraDestination != null) rig.BlendTo(option.CameraDestination);
                controller.enabled = false;
                var aro = FindAnyObjectByType<SemestreFinal.Interaction.AroHorario>();
                if (aro != null) aro.SetState(SemestreFinal.Interaction.AroHorario.State.Hidden);
                Invoke(nameof(KillLight), 0.55f);
            }

            private void KillLight()
            {
                foreach (var flicker in FindObjectsByType<FluorescentFlicker>(FindObjectsSortMode.None))
                    if (flicker.name.StartsWith("F2_")) flicker.SetMode(FluorescentFlicker.Mode.Dead);
            }

            private void LateUpdate()
            {
                if (encoder == null) return;

                float t = Time.unscaledTime - startTime;
                while (nextStep < script.Length && t >= script[nextStep].time)
                    script[nextStep++].action(this);
                if (encoder == null) return; // Finish() en este fotograma.

                // ¿Toca fotograma de vídeo? Si el editor va a más de 30 fps, la mayoría de fotogramas no se graban.
                if (frameIndex / (float)Fps > t) return;

                var camera = Camera.main;
                if (camera != null) // Mientras se carga otra escena puede no haber cámara: se repite el último fotograma.
                {
                    var previous = camera.targetTexture;
                    camera.targetTexture = target;
                    camera.Render();
                    camera.targetTexture = previous;

                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    RenderTexture.active = null;

                    // El fundido a negro se dibuja con OnGUI, que la cámara no ve: se aplica aquí.
                    float dark = SemestreFinal.Gameplay.SceneTransition.Darkness;
                    if (dark > 0f)
                    {
                        var pixels = frame.GetPixels32();
                        byte k = (byte)Mathf.RoundToInt(255f * (1f - dark));
                        for (int i = 0; i < pixels.Length; i++)
                        {
                            pixels[i].r = (byte)(pixels[i].r * k / 255);
                            pixels[i].g = (byte)(pixels[i].g * k / 255);
                            pixels[i].b = (byte)(pixels[i].b * k / 255);
                        }
                        frame.SetPixels32(pixels);
                    }
                    frame.Apply();
                }

                if (snapNext != null)
                {
                    File.WriteAllBytes(Path.GetFullPath($"Captures/{snapNext}.png"), frame.EncodeToPNG());
                    snapNext = null;
                }

                int repeated = 0;
                while (frameIndex / (float)Fps <= t)
                {
                    encoder.AddFrame(frame);
                    AddAudioChunk();
                    frameIndex++;
                    repeated++;
                }
                if (repeated > 1) lateFrames += repeated - 1;
            }

            // Audio: el editor en batch no da acceso a lo que suena, así que se mezclan aquí las palmadas
            // (mismos clips, tono y volumen que en el juego, con la atenuación por distancia del AudioSource).
            private const int SampleRate = 48000, SamplesPerFrame = SampleRate / Fps;
            private readonly System.Collections.Generic.List<float> mix = new System.Collections.Generic.List<float>();
            private long samplesWritten;

            private void OnClap(AudioClip clip, float pitch, float volume, Vector3 position)
            {
                var data = new float[clip.samples * clip.channels];
                if (!clip.GetData(data, 0)) return;
                Debug.Log($"[Instituto] Palmada a los {Time.unscaledTime - startTime:0.00} s");
                float distance = Camera.main != null ? Vector3.Distance(Camera.main.transform.position, position) : 3f;
                float gain = volume * Mathf.Clamp01(1.5f / Mathf.Max(distance, 0.01f)) * 1.6f;
                long start = System.Math.Max(samplesWritten, (long)((Time.unscaledTime - startTime) * SampleRate));
                float step = pitch * clip.frequency / SampleRate;
                int length = (int)((clip.samples - 1) / step);
                for (int i = 0; i < length; i++)
                {
                    float src = i * step;
                    int a = (int)src;
                    float s = Mathf.Lerp(data[a * clip.channels], data[(a + 1) * clip.channels], src - a) * gain;
                    long index = start - samplesWritten + i;
                    while (mix.Count <= index) mix.Add(0f);
                    mix[(int)index] += s;
                }
            }

            private void AddAudioChunk()
            {
                var chunk = new Unity.Collections.NativeArray<float>(SamplesPerFrame * 2, Unity.Collections.Allocator.Temp);
                int available = Mathf.Min(SamplesPerFrame, mix.Count);
                for (int i = 0; i < available; i++)
                {
                    float s = (float)System.Math.Tanh(mix[i]); // Limitador suave: nada de saturar.
                    chunk[i * 2] = s;
                    chunk[i * 2 + 1] = s;
                }
                mix.RemoveRange(0, available);
                samplesWritten += SamplesPerFrame;
                encoder.AddSamples(chunk);
                chunk.Dispose();
            }

            private int lateFrames;
            private string snapNext; // Si no es nulo, el siguiente fotograma grabado se guarda también como PNG.

            private void Finish()
            {
                encoder.Dispose(); // Cierra el MP4.
                encoder = null;
                Debug.Log($"[Instituto] Vídeo terminado: {frameIndex} fotogramas ({lateFrames} repetidos por ir con retraso).");
                EditorApplication.Exit(0);
            }

            private void OnDestroy()
            {
                SemestreFinal.Audio.ClapSound.Played -= OnClap;
                encoder?.Dispose();
                if (target != null) target.Release();
            }
        }
    }
}
