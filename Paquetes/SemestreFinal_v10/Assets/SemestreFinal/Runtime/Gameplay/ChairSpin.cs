// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using UnityEngine;

namespace SemestreFinal.Gameplay
{
    /// <summary>
    /// Silla giratoria con alguien encima: empieza de espaldas (mirando a la ventana) y, cuando el jugador se acerca,
    /// gira despacio hasta quedar de cara, con un pequeño "pasarse y frenar" al final, como una silla de oficina real.
    /// </summary>
    /// <remarks>
    /// Va en la parte giratoria de la silla (asiento, respaldo, brazos y el personaje como hijos); la base se queda quieta.
    /// La escena se guarda en la pose final (de cara): el giro inicial se aplica al empezar el Play.
    /// Se dispara con un paso de <see cref="SeatIntro"/>; si se salta la intro, la silla queda ya girada.
    /// </remarks>
    [DisallowMultipleComponent]
    public class ChairSpin : MonoBehaviour
    {
        [SerializeField] private SeatIntro intro;
        [Tooltip("Paso del recorrido del jugador en el que empieza el giro (2 = acercándose a la mesa).")]
        [SerializeField] private int spinAtStep = 2;
        [Tooltip("Si es ≥ 0, gira a los X segundos de empezar la intro (en vez de en un paso del recorrido).")]
        [SerializeField] private float spinAtSeconds = -1f;
        [Tooltip("Giro inicial respecto a la pose final (180 = de espaldas; ±90 = de perfil). Negativo = gira al otro lado.")]
        [SerializeField] private float startAngle = 180f;
        [SerializeField, Min(0.1f)] private float duration = 2.4f;
        [Tooltip("Cuánto se pasa al final antes de frenar (grados).")]
        [SerializeField] private float overshoot = 5f;
        [Tooltip("La mirada (HeadTracker o AnimatorLookAt) empieza a seguir al jugador cuando la silla gira.")]
        [SerializeField] private Behaviour headTracker;
        [SerializeField] private AudioSource creakSource;

        /// <summary>Se dispara cuando la silla empieza a girar.</summary>
        public event System.Action SpinStarted;

        /// <summary>Se dispara cuando la silla termina de girar (ya de cara al jugador).</summary>
        public event System.Action SpinFinished;

        private Quaternion finalLocal;
        private float t = -1f;

        private void SetLook(bool on)
        {
            if (headTracker is AnimatorLookAt look) look.Active = on;
            else if (headTracker != null) headTracker.enabled = on;
        }

        private void Awake()
        {
            finalLocal = transform.localRotation;
            ResetToStart();
        }

        /// <summary>De espaldas otra vez, a la espera del giro (también si la intro se reinicia).</summary>
        public void ResetToStart()
        {
            t = -1f;
            transform.localRotation = finalLocal * Quaternion.Euler(0f, startAngle, 0f);
            SetLook(false);
        }

        private void OnEnable()
        {
            if (intro == null) return;
            intro.StepStarted += OnStep;
            intro.onFinished.AddListener(SnapIfPending);
        }

        private void OnDisable()
        {
            if (intro == null) return;
            intro.StepStarted -= OnStep;
            intro.onFinished.RemoveListener(SnapIfPending);
        }

        private void OnStep(int step)
        {
            if (step == 1) // La intro (re)empieza.
            {
                ResetToStart();
                introStart = Time.unscaledTime;
            }
            if (spinAtSeconds < 0f && step == spinAtStep) Spin();
        }

        private float introStart = -1f;

        public void Spin()
        {
            if (t >= 0f) return;
            t = 0f;
            SetLook(true);
            if (creakSource != null) creakSource.Play();
            SpinStarted?.Invoke();
        }

        /// <summary>Si el jugador salta la intro antes del giro, la silla aparece ya de cara.</summary>
        private void SnapIfPending()
        {
            if (t >= 0f) return;
            t = duration;
            transform.localRotation = finalLocal;
            SetLook(true);
            SpinStarted?.Invoke();
            SpinFinished?.Invoke();
        }

        private void Update()
        {
            if (t < 0f && spinAtSeconds >= 0f && introStart >= 0f && Time.unscaledTime - introStart >= spinAtSeconds)
                Spin();
            if (t < 0f || t >= duration) return;
            t = Mathf.Min(duration, t + Time.unscaledDeltaTime);

            // 0–80 %: arranque lento y giro hasta pasarse un poco. 80–100 %: vuelve y frena.
            float u = t / duration;
            float over = -Mathf.Sign(startAngle) * overshoot; // Se pasa siempre en el sentido del giro.
            float angle;
            if (u < 0.8f)
            {
                float k = u / 0.8f;
                k = k * k * k * (k * (6f * k - 15f) + 10f); // smootherstep
                angle = Mathf.Lerp(startAngle, over, k);
            }
            else
            {
                float k = (u - 0.8f) / 0.2f;
                angle = Mathf.Lerp(over, 0f, k * k * (3f - 2f * k));
            }
            transform.localRotation = finalLocal * Quaternion.Euler(0f, angle, 0f);
            if (t >= duration) SpinFinished?.Invoke();
        }
    }
}
