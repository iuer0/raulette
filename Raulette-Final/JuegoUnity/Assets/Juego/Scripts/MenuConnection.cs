using System.Collections;
using SemestreFinal.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Lacetania.Roulette
{
    // Conecta el menú del aula a las pantallas y al audio de la partida.
    public sealed class MenuConnection : MonoBehaviour
    {
        public MenuController controller;
        public AudioClip menuMusic, creditsMusic;
        private AudioSource source, creditsSource;
        private MenuOption.Kind page = MenuOption.Kind.Custom;
        private readonly MenuSettings settings = new MenuSettings();
        private readonly MenuCredits credits = new MenuCredits();
        private float creditsMix, creditsReadyAt = -1;
        private float settingsOpacity;
        private float settingsReadyAt = -1;
        private Coroutine playTransition;
        private float playFade;
        private CharacterSelection characterSelection;
        private readonly QuickTutorial tutorial = new QuickTutorial();
        internal QuickTutorial Tutorial => tutorial;
        private MenuOption pendingPlay;
        private MenuStartupIntro startupIntro;
        internal bool IntroRunning => startupIntro != null && startupIntro.Running;
        internal MenuStartupIntro StartupIntro => startupIntro;
        internal CharacterSelection Selection => characterSelection;
        // PvP en red (Docs/PVP.md, paso 5): crear o unirse, después selección en red.
        private readonly NetLobbyMenu network = new NetLobbyMenu();
        internal NetLobbyMenu Network => network;

        private static float UiScale => Mathf.Max(.01f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));

        internal static Vector2 ScreenToCanvas(Vector2 point) =>
            new Vector2(point.x - Screen.width * .5f, Screen.height * .5f - point.y) / UiScale;

        private void Start()
        {
            AudioListener.volume = 1;
            GamePreferences.ApplyDisplay();
            if (controller == null) controller = FindFirstObjectByType<MenuController>();
            if (controller != null) controller.OptionConfirmed += OnConfirmed;
            if (controller != null) controller.DeferPlayEntrance = true;
            if (controller != null) controller.PaperPresentation = true;
            characterSelection = new CharacterSelection(CharacterRoster.Load());
            characterSelection.Cancelled = () =>
            {
                if (characterSelection.Networked)
                {
                    // Atrás o rival desconectado: se cierra la conexión y se vuelve a la pantalla de red.
                    NetLink.EndCurrent();
                    network.Open(characterSelection.LostReason?.ToUpperInvariant());
                    return;
                }
                pendingPlay = null;
                if (controller != null) controller.InputBlocked = false;
            };
            network.Connected = link => characterSelection.OpenNetwork(link);
            network.Closed = () =>
            {
                pendingPlay = null;
                if (controller != null) controller.InputBlocked = false;
            };
            MenuArt.NetworkRequested = OpenNetwork;
            characterSelection.Completed = () =>
            {
                tutorial.Open(() =>
                {
                    controller.InputBlocked = false;
                    controller.BeginPlayEntrance(pendingPlay);
                    playTransition = StartCoroutine(EnterClassroom(pendingPlay));
                });
            };
            source = CreateMusicSource(menuMusic);
            creditsSource = CreateMusicSource(creditsMusic);
            startupIntro = MenuStartupIntro.Begin(controller, transform);
            ApplyAudio(0);
            // Start the decoder while the intro is still black, then fade volume.
            if (menuMusic != null) source.Play();

            foreach (var label in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (label.name == "Pizarra_Ajustes")
                {
                    label.text = "<b>NORMAS DEL CENTRO</b>\n\nAJUSTES";
                    break;
                }
        }

        private AudioSource CreateMusicSource(AudioClip clip)
        {
            var audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = true;
            audioSource.clip = clip;
            return audioSource;
        }

        internal void OpenNetwork() => OpenNetwork(null);

        private void OpenNetwork(string notice)
        {
            if (playTransition != null || controller == null || controller.InputBlocked || network.Visible) return;
            // La entrada al aula usa la misma puerta que «JUGAR».
            pendingPlay = System.Array.Find(FindObjectsByType<MenuOption>(FindObjectsSortMode.None),
                option => option.OptionKind == MenuOption.Kind.Play);
            if (pendingPlay == null) return;
            controller.InputBlocked = true;
            network.Open(notice);
        }

        private void OnDestroy()
        {
            if (MenuArt.NetworkRequested == (System.Action)OpenNetwork) MenuArt.NetworkRequested = null;
            // Si se sale del menú sin haber entrado en la partida, la conexión a medias se cierra.
            if (network.Link != null) network.Close();
            if (controller != null) controller.OptionConfirmed -= OnConfirmed;
            startupIntro?.Dispose();
            credits.Dispose();
        }

        private void Update()
        {
            if(controller!=null && controller.IsQuitting)playFade=Mathf.MoveTowards(playFade,1,Time.unscaledDeltaTime/.65f);
            startupIntro?.Advance(Time.unscaledDeltaTime, Keyboard.current != null && Keyboard.current.spaceKey.isPressed);
            if(!IntroRunning && controller!=null && !controller.InputBlocked && !controller.IsAtDestination && !controller.IsCameraMoving)
                MenuArt.ReadInput(controller);
            // Vuelta de una partida en red que terminó sin querer: se reabre la pantalla de red con el motivo.
            if (NetLobbyMenu.NoticeOnReturn != null && !IntroRunning && controller != null && !controller.InputBlocked &&
                !controller.IsAtDestination && !controller.IsCameraMoving)
            {
                string notice = NetLobbyMenu.NoticeOnReturn.ToUpperInvariant();
                NetLobbyMenu.NoticeOnReturn = null;
                OpenNetwork(notice);
            }
            network.Update();
            characterSelection?.ReadInput();
            tutorial.ReadInput();
            if (page != MenuOption.Kind.Custom)
            {
                if (controller == null || !controller.IsAtDestination ||
                    (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
                    ClosePage();
                else if (!controller.IsCameraMoving)
                {
                    if (page == MenuOption.Kind.Settings)
                    {
                        if (settingsReadyAt < 0) settingsReadyAt = Time.unscaledTime + .18f;
                        if (settingsOpacity >= .95f && settings.ReadInput()) ClosePage();
                    }
                    if (page == MenuOption.Kind.Credits && creditsReadyAt < 0) creditsReadyAt = Time.unscaledTime + .20f;
                    if (page == MenuOption.Kind.Credits && !credits.Showing && Time.unscaledTime >= creditsReadyAt)
                    {
                        credits.Open();
                        if (creditsMusic != null) creditsSource.Play();
                    }
                }
            }
            float dt = Time.unscaledDeltaTime;
            bool showSettings = page == MenuOption.Kind.Settings && settingsReadyAt >= 0 && Time.unscaledTime >= settingsReadyAt;
            settingsOpacity = Mathf.MoveTowards(settingsOpacity, showSettings ? 1f : 0f, dt / .24f);
            if (credits.Advance(dt)) ClosePage();
            ApplyAudio(dt);
        }

        private void ApplyAudio(float dt)
        {
            bool playCredits = credits.Showing && creditsMusic != null;
            creditsMix = Mathf.MoveTowards(creditsMix, playCredits ? 1f : 0f, dt / .78f);
            float introGain = startupIntro != null ? startupIntro.MusicGain : 1f;
            float gain = GamePreferences.Music * .30f * (1 - playFade) * introGain;
            if (menuMusic != null && !source.isPlaying && introGain > 0) source.Play();
            source.volume = gain * (1 - creditsMix);
            creditsSource.volume = gain * creditsMix;
            if (!playCredits && creditsMix <= 0 && creditsSource.isPlaying) creditsSource.Stop();
            if (controller != null) controller.SetEffectsVolume(GamePreferences.Effects);
        }

        private void OnConfirmed(MenuOption option)
        {
            if (option.OptionKind == MenuOption.Kind.Play)
            {
                if (playTransition != null) return;
                pendingPlay = option;
                controller.InputBlocked = true;
                characterSelection.Open();
            }
            else if (option.OptionKind == MenuOption.Kind.Settings || option.OptionKind == MenuOption.Kind.Credits)
            {
                page = option.OptionKind;
                if(page==MenuOption.Kind.Settings)settings.Prepare();
                creditsReadyAt = -1;
                settingsReadyAt = -1;
            }
        }

        private IEnumerator EnterClassroom(MenuOption option)
        {
            // The controller starts the camera move after invoking OptionConfirmed.
            yield return null;
            bool hasDoorShot = option.CameraDestination != null && controller.IsAtDestination;
            while (hasDoorShot && controller.IsAtDestination && controller.IsCameraMoving)
                yield return null;

            if (hasDoorShot)
                yield return new WaitForSecondsRealtime(.16f);

            const float duration = .30f;
            while (playFade < 1f && (!hasDoorShot || controller.IsAtDestination))
            {
                playFade = Mathf.MoveTowards(playFade, 1f, Time.unscaledDeltaTime / duration);
                yield return null;
            }
            if (!hasDoorShot || controller.IsAtDestination)
            {
                ClassroomEntrance.Request();
                SceneManager.LoadScene("Juego");
                yield break;
            }

            while (playFade > 0)
            {
                playFade = Mathf.MoveTowards(playFade, 0, Time.unscaledDeltaTime / duration);
                yield return null;
            }
            playTransition = null;
        }

        private void ClosePage()
        {
            if (page == MenuOption.Kind.Settings) PlayerPrefs.Save();
            page = MenuOption.Kind.Custom;
            settings.CancelDrag();
            credits.Hide();
            if (controller != null && controller.IsAtDestination) controller.ReturnHome();
        }

        private void OnGUI()
        {
            var matrix = GUI.matrix;
            float scale = UiScale;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width * .5f, Screen.height * .5f), Quaternion.identity, Vector3.one * scale);
            Vector2 size = new Vector2(Screen.width, Screen.height) / scale;
            var screen = new Rect(-size * .5f, size);
            if (settingsOpacity <= 0 && !credits.Visible && !(characterSelection?.Visible ?? false) && !tutorial.Visible && !network.Visible)
                MenuArt.Main(screen,controller,!IntroRunning && !controller.InputBlocked && !controller.IsAtDestination && !controller.IsCameraMoving);
            if (settingsOpacity > 0)
            {
                Color previous = GUI.color;
                GUI.color = new Color(1, 1, 1, settingsOpacity);
                settings.Draw(screen);
                GUI.color = previous;
            }
            if (credits.Visible)
                credits.Draw(screen);
            network.Draw(screen);
            if (characterSelection != null && characterSelection.Visible) characterSelection.Draw(screen);
            tutorial.Draw(screen);
            GUI.matrix = matrix;
            startupIntro?.Draw();
            if (playFade > 0)
            {
                Color previous = GUI.color;
                GUI.color = new Color(0,0,0,playFade);
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
                GUI.color=previous;
            }
        }
    }
}
