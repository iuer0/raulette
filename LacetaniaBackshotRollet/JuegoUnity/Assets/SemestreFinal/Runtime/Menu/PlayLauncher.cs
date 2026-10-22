// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using SemestreFinal.Gameplay;
using UnityEngine;

namespace SemestreFinal.Menu
{
    /// <summary>
    /// JUGAR en el menú: deja que la cámara llegue a la puerta del aula y carga la partida con un fundido a negro.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayLauncher : MonoBehaviour
    {
        [SerializeField] private MenuController controller;
        [Tooltip("Escena de la partida (nombre en Build Settings).")]
        [SerializeField] private string gameScene = "AulaProfesores";
        [Tooltip("Segundos tras confirmar antes de empezar a fundir (lo que tarda la cámara en llegar al aula).")]
        [SerializeField] private float delay = 1.0f;

        private void OnEnable()
        {
            if (controller == null) controller = FindAnyObjectByType<MenuController>();
            if (controller != null) controller.OptionConfirmed += OnConfirmed;
        }

        private void OnDisable()
        {
            if (controller != null) controller.OptionConfirmed -= OnConfirmed;
        }

        private void OnConfirmed(MenuOption option)
        {
            if (option.OptionKind != MenuOption.Kind.Play) return;
            SceneTransition.Load(gameScene, delay);
        }
    }
}
