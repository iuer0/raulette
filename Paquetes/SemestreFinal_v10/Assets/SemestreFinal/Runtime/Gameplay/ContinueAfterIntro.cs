// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using UnityEngine;

namespace SemestreFinal.Gameplay
{
    /// <summary>
    /// Al terminar la escena de llegada (jugador sentado), espera un momento y pasa a la escena de la partida
    /// con un fundido a negro. Sin escena, no hace nada (la partida sigue en esta misma escena).
    /// </summary>
    [DisallowMultipleComponent]
    public class ContinueAfterIntro : MonoBehaviour
    {
        [SerializeField] private SeatIntro intro;
        [Tooltip("Escena de la partida (nombre en Build Settings). Vacío = quedarse aquí.")]
        [SerializeField] private string nextScene = "";
        [Tooltip("Segundos sentado, con el rival mirando, antes de fundir a negro.")]
        [SerializeField, Min(0f)] private float delay = 1.8f;

        private void OnEnable()
        {
            if (intro != null) intro.onFinished.AddListener(Continue);
        }

        private void OnDisable()
        {
            if (intro != null) intro.onFinished.RemoveListener(Continue);
        }

        private void Continue()
        {
            if (!string.IsNullOrEmpty(nextScene)) SceneTransition.Load(nextScene, delay, fadeOut: 1.0f);
        }
    }
}
