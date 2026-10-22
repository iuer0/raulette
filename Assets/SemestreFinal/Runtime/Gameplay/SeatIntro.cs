// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace SemestreFinal.Gameplay
{
    /// <summary>
    /// Pequeña escena de llegada en primera persona: el jugador entra, camina hasta su silla, la aparta,
    /// se sienta y la cámara termina en la pose de juego. Va en la cámara del jugador.
    /// </summary>
    /// <remarks>
    /// Recorrido por pasos: cada paso mueve la cámara desde la pose anterior hasta <see cref="Step.pose"/>.
    /// Los tramos "caminando" se encadenan sin frenar y llevan balanceo de pasos; el resto acelera y frena.
    /// Se puede saltar (Espacio, Enter o Escape). Todo con Time.unscaledDeltaTime, como el resto del proyecto.
    /// </remarks>
    [DisallowMultipleComponent]
    public class SeatIntro : MonoBehaviour
    {
        [Serializable]
        public struct Step
        {
            public Transform pose;
            [Min(0f)] public float duration;
            [Tooltip("Caminando: velocidad constante y balanceo de pasos.")]
            public bool walking;
        }

        [Tooltip("El primero es la pose inicial (su duración no se usa). El último, la pose sentado.")]
        [SerializeField] private Step[] steps = new Step[0];
        [SerializeField] private bool playOnStart = true;

        [Header("Silla")]
        [SerializeField] private Transform chair;
        [Tooltip("Paso durante el que se aparta la silla (al llegar). En el último paso vuelve a su sitio.")]
        [SerializeField] private int pullChairAtStep = 4;
        [SerializeField] private Vector3 chairPullOffset = new Vector3(0f, 0f, -0.32f);
        [SerializeField] private float chairPullYaw = 12f;

        [Header("Caminar y sentarse")]
        [SerializeField] private float stepLength = 0.65f;
        [SerializeField] private float bobHeight = 0.022f;
        [SerializeField] private float bobRoll = 0.6f;
        [Tooltip("Cuánto baja el cuerpo de más al dejarse caer en la silla antes de asentarse.")]
        [SerializeField] private float sitDip = 0.035f;
        [SerializeField] private float idleBreath = 0.004f;

        [Header("Otros")]
        [Tooltip("El cuerpo del propio jugador: la cámara lo atravesaría al sentarse.")]
        [SerializeField] private GameObject[] hideWhilePlaying = new GameObject[0];

        public UnityEvent onFinished = new UnityEvent();

        /// <summary>Se dispara al empezar cada tramo del recorrido (1 = primer tramo tras la pose inicial).</summary>
        public event Action<int> StepStarted;

        public bool IsPlaying { get; private set; }

        private int index;
        private float stepT;
        private Pose from;
        private Vector3 lastBasePosition;
        private float stepPhase, walking;
        private Vector3 chairBasePosition;
        private Quaternion chairBaseRotation;

        private void Start()
        {
            if (chair != null)
            {
                chairBasePosition = chair.position;
                chairBaseRotation = chair.rotation;
            }
            if (playOnStart) Play();
        }

        public void Play()
        {
            if (steps.Length < 2 || steps[0].pose == null) return;
            foreach (var go in hideWhilePlaying)
                if (go != null) go.SetActive(false);

            index = 1;
            stepT = 0f;
            from = new Pose(steps[0].pose.position, steps[0].pose.rotation);
            transform.SetPositionAndRotation(from.position, from.rotation);
            lastBasePosition = from.position;
            IsPlaying = true;
            StepStarted?.Invoke(index);
        }

        public void Skip()
        {
            if (!IsPlaying) return;
            var last = steps[steps.Length - 1].pose;
            transform.SetPositionAndRotation(last.position, last.rotation);
            if (chair != null) chair.SetPositionAndRotation(chairBasePosition, chairBaseRotation);
            Finish();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (!IsPlaying)
            {
                // Sentado: solo la respiración.
                if (steps.Length > 0 && steps[steps.Length - 1].pose != null)
                {
                    var seated = steps[steps.Length - 1].pose;
                    transform.position = seated.position + Vector3.up * (Mathf.Sin(Time.unscaledTime * 1.4f) * idleBreath);
                }
                return;
            }

            if (SkipPressed())
            {
                Skip();
                return;
            }

            var step = steps[index];
            stepT = Mathf.Clamp01(stepT + dt / Mathf.Max(0.01f, step.duration));

            bool easeIn = !step.walking || !steps[index - 1].walking || index == 1;
            bool easeOut = !step.walking || index == steps.Length - 1 || !steps[index + 1].walking;
            float e = Ease(stepT, easeIn, easeOut);
            float er = stepT * stepT * (3f - 2f * stepT);

            var basePosition = Vector3.Lerp(from.position, step.pose.position, e);
            var baseRotation = Quaternion.Slerp(from.rotation, step.pose.rotation, er);

            // Pasos: el balanceo depende de la distancia recorrida (girar sobre el sitio no "camina").
            float moved = Vector3.Distance(basePosition, lastBasePosition);
            lastBasePosition = basePosition;
            stepPhase += moved / stepLength * Mathf.PI;
            float target = step.walking ? 1f : 0f;
            walking = Mathf.MoveTowards(walking, target, dt * 3f);

            var offset = Vector3.up * (Mathf.Sin(stepPhase * 2f) * bobHeight * walking);
            var roll = Quaternion.Euler(0f, 0f, Mathf.Sin(stepPhase) * bobRoll * walking);

            bool sitting = index == steps.Length - 1;
            if (sitting) offset += Vector3.down * (Mathf.Sin(stepT * Mathf.PI) * sitDip);

            transform.SetPositionAndRotation(basePosition + offset, baseRotation * roll);
            AnimateChair(sitting);

            if (stepT >= 1f)
            {
                from = new Pose(step.pose.position, step.pose.rotation);
                stepT = 0f;
                if (++index >= steps.Length) Finish();
                else StepStarted?.Invoke(index);
            }
        }

        private void AnimateChair(bool sitting)
        {
            if (chair == null) return;
            float k;
            if (index == pullChairAtStep) k = stepT * stepT * (3f - 2f * stepT);        // Apartarla.
            else if (sitting) k = 1f - stepT * stepT * (3f - 2f * stepT);              // Acercarla al sentarse.
            else if (index > pullChairAtStep) k = 1f;
            else return;

            chair.SetPositionAndRotation(
                chairBasePosition + chairBaseRotation * chairPullOffset * k,
                chairBaseRotation * Quaternion.Euler(0f, chairPullYaw * k, 0f));
        }

        private void Finish()
        {
            IsPlaying = false;
            onFinished.Invoke();
        }

        /// <summary>Acelera al empezar y/o frena al terminar; sin eso, velocidad constante (tramos encadenados).</summary>
        private static float Ease(float t, bool easeIn, bool easeOut)
        {
            if (easeIn && easeOut) return t * t * (3f - 2f * t);
            if (easeIn) return t * t * (2f - t);
            if (easeOut) return t * (1f + t - t * t);
            return t;
        }

        private static bool SkipPressed()
        {
            var keyboard = Keyboard.current;
            return keyboard != null &&
                   (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame);
        }
    }
}
