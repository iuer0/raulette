using SemestreFinal.Menu;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

namespace Lacetania.Roulette
{
    // Conecta el menú suministrado a esta partida local.
    public sealed class MenuConnection : MonoBehaviour
    {
        public MenuController controller;
        public AudioClip menuMusic;
        private AudioSource source;
        private MenuOption.Kind page = MenuOption.Kind.Custom;
        private TMP_Text settingsBoard;
        private Camera menuCamera;

        private void Start()
        {
            AudioListener.volume = PlayerPrefs.GetFloat("UltimaBala_Volumen", 1f);
            if (controller == null) controller = FindFirstObjectByType<MenuController>();
            if (controller != null) controller.OptionConfirmed += OnConfirmed;
            source = gameObject.AddComponent<AudioSource>();
            source.clip = menuMusic; source.loop = true; source.volume = .3f;
            if (menuMusic != null) source.Play();
            menuCamera = Camera.main;
            foreach (var label in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (label.name == "Pizarra_Ajustes") { settingsBoard = label; break; }
            WriteSettingsBoard();
        }
        private void OnDestroy()
        {
            if (controller != null) controller.OptionConfirmed -= OnConfirmed;
        }
        private void Update()
        {
            if (page != MenuOption.Kind.Custom && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                ClosePage();
            if (page != MenuOption.Kind.Settings) return;
            float old = AudioListener.volume;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame)
                    AudioListener.volume = Mathf.Clamp01(old - .1f);
                if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame)
                    AudioListener.volume = Mathf.Clamp01(old + .1f);
            }
            if (menuCamera != null && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                var ray = menuCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
                if (Physics.Raycast(ray, out var hit, 8f) && hit.collider.name == "Pizarra_Tablero")
                {
                    float x = hit.collider.transform.InverseTransformPoint(hit.point).x;
                    AudioListener.volume = Mathf.Clamp01((x + .42f) / .84f);
                }
            }
            if (!Mathf.Approximately(old, AudioListener.volume))
            {
                PlayerPrefs.SetFloat("UltimaBala_Volumen", AudioListener.volume);
                WriteSettingsBoard();
            }
        }
        private void OnConfirmed(MenuOption option)
        {
            // JUGAR lo gestiona PlayLauncher (menú): aula de profesores (llegada) y, al sentarse, la escena Juego.
            if (option.OptionKind == MenuOption.Kind.PrivateMatch)
                SceneManager.LoadScene("Juego");
            else if (option.OptionKind == MenuOption.Kind.Settings || option.OptionKind == MenuOption.Kind.Credits)
                page = option.OptionKind;
        }

        private void WriteSettingsBoard()
        {
            if (settingsBoard == null) return;
            int marks = Mathf.RoundToInt(AudioListener.volume * 10);
            settingsBoard.text = "<b>NORMAS DEL CENTRO</b>\n\n" +
                $"VOLUMEN  {Mathf.RoundToInt(AudioListener.volume * 100)} %\n" +
                "<color=#B87236>" + new string('=', marks) + "|" + new string('=', 10 - marks) + "</color>\n\n" +
                "CLIC EN LA PIZARRA O  ←  →\nESC  VOLVER";
        }

        private void ClosePage()
        {
            page = MenuOption.Kind.Custom;
            if (controller != null) controller.ReturnHome();
        }
    }
}
