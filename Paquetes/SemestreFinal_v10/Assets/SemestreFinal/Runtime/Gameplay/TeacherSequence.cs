// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using UnityEngine;

namespace SemestreFinal.Gameplay
{
    /// <summary>
    /// Dirige al profesor durante la escena de llegada:
    /// aplauso lento de espaldas mientras el jugador se acerca → (la silla gira) quieto mirándolo → se inclina hacia
    /// delante cuando el jugador se sienta.
    /// </summary>
    /// <remarks>
    /// Los estados del Animator Controller se llaman como las constantes de abajo. El giro lo hace <see cref="ChairSpin"/>;
    /// la mirada, <see cref="AnimatorLookAt"/>, que se activa en cuanto la silla empieza a girar.
    /// </remarks>
    [DisallowMultipleComponent]
    public class TeacherSequence : MonoBehaviour
    {
        public const string Idle = "Reposo", Clap = "Aplauso", Lean = "Apoyarse";

        [SerializeField] private SeatIntro intro;
        [SerializeField] private ChairSpin chair;
        [SerializeField] private Animator animator;
        [SerializeField, Min(0f)] private float crossFade = 0.4f;

        private void OnEnable()
        {
            if (chair != null) chair.SpinStarted += OnSpinStarted;
            if (intro != null)
            {
                intro.StepStarted += OnStep;
                intro.onFinished.AddListener(OnSeated);
            }
        }

        private void OnDisable()
        {
            if (chair != null) chair.SpinStarted -= OnSpinStarted;
            if (intro != null)
            {
                intro.StepStarted -= OnStep;
                intro.onFinished.RemoveListener(OnSeated);
            }
        }

        private bool seated;

        private void OnStep(int step)
        {
            if (step != 1) return;
            seated = false;
            Play(Clap, 0f); // La intro (re)empieza: de espaldas, aplaudiendo despacio mientras el jugador se acerca.
        }

        // Deja de aplaudir cuando la silla empieza a girar y se queda quieto, mirando al jugador.
        // (Si se ha saltado la intro, el giro y el "sentarse" llegan juntos: manda el sentarse.)
        private void OnSpinStarted()
        {
            if (!seated) Play(Idle, crossFade * 2f);
        }

        [Tooltip("Inclinarse hacia delante cuando el jugador se sienta. Desactivado: se queda quieto y serio, mirándolo.")]
        [SerializeField] private bool leanOnSeated = false;

        private void OnSeated()
        {
            seated = true;
            if (leanOnSeated) Play(Lean, crossFade * 1.5f);
        }

        private void Play(string state, float fade)
        {
            if (animator == null) return;
            if (fade <= 0f) animator.Play(state, 0, 0f);
            else animator.CrossFadeInFixedTime(state, fade);
        }
    }
}
