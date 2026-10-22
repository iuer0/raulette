// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using UnityEngine;

namespace SemestreFinal.Menu
{
    /// <summary>
    /// "Cabeza" del jugador en el menú: cámara a la altura de los ojos que gira o da unos pasos
    /// hacia el destino físico de cada opción, con movimiento de cámara en mano (respiración, deriva,
    /// pulso, pasos y parada) para sentir que alguien la sujeta.
    /// </summary>
    /// <remarks>
    /// Jerarquía esperada: este componente en un objeto raíz ("PlayerHead") y la cámara como hijo
    /// (<see cref="swayTarget"/>), para que el balanceo no interfiera con las transiciones.
    /// Si más adelante se usa Cinemachine, este componente se puede sustituir sin tocar el menú.
    /// </remarks>
    [DisallowMultipleComponent]
    public class MenuCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform swayTarget;
        [SerializeField, Min(0.05f)] private float blendDuration = 1.0f;

        [Header("Cámara en mano")]
        [Tooltip("Multiplicador global. 0 = cámara fija (opción de accesibilidad en Ajustes).")]
        [SerializeField, Range(0f, 2f)] private float handheld = 1f;
        [Tooltip("Subida y bajada del pecho (m) y respiraciones por segundo (~13 por minuto).")]
        [SerializeField] private float breathAmplitude = 0.006f;
        [SerializeField] private float breathRate = 0.22f;
        [Tooltip("Deriva lenta de la mano: cabeceo, giro y alabeo (grados).")]
        [SerializeField] private Vector3 driftAngles = new Vector3(0.5f, 0.65f, 0.35f);
        [SerializeField] private float driftPosition = 0.007f;
        [SerializeField] private float driftFrequency = 0.17f;
        [Tooltip("Temblor fino del pulso (grados). Muy pequeño: se nota, no se ve.")]
        [SerializeField] private float tremorAngle = 0.035f;
        [SerializeField] private float tremorFrequency = 6.5f;

        [Header("Pasos y parada")]
        [SerializeField] private float stepLength = 0.7f;
        [SerializeField] private float stepBob = 0.01f;
        [SerializeField] private float stepRoll = 0.3f;
        [Tooltip("Cabeceo al detenerse en un destino, como quien frena con la cámara en la mano.")]
        [SerializeField] private float settleAngle = 0.5f;

        public bool IsBlending { get; private set; }

        /// <summary>Intensidad de la cámara en mano (0 = fija). Para enlazarlo con Ajustes.</summary>
        public float Handheld { get => handheld; set => handheld = Mathf.Clamp(value, 0f, 2f); }

        private Pose home, from, to;
        private float blendT = 1f;
        private Vector3 lastPosition;
        private float stepPhase, walking, settle;

        private void Awake()
        {
            home = new Pose(transform.position, transform.rotation);
            lastPosition = transform.position;
        }

        public void BlendTo(Transform target)
        {
            if (target != null) BlendTo(new Pose(target.position, target.rotation));
        }

        public void BlendTo(Pose target)
        {
            from = new Pose(transform.position, transform.rotation);
            to = target;
            blendT = 0f;
            IsBlending = true;
        }

        public void BlendHome() => BlendTo(home);

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (IsBlending)
            {
                blendT = Mathf.Clamp01(blendT + dt / blendDuration);
                float e = blendT * blendT * (3f - 2f * blendT); // ease in-out
                transform.SetPositionAndRotation(
                    Vector3.Lerp(from.position, to.position, e),
                    Quaternion.Slerp(from.rotation, to.rotation, e));
                if (blendT >= 1f)
                {
                    IsBlending = false;
                    settle = 1f;
                }
            }

            if (swayTarget != null) ApplyHandheld(dt);
        }

        private void ApplyHandheld(float dt)
        {
            float time = Time.unscaledTime;

            // Pasos: el balanceo depende de la distancia recorrida, no del tiempo; girar sobre el sitio no "camina".
            float moved = Vector3.Distance(transform.position, lastPosition);
            lastPosition = transform.position;
            stepPhase += moved / stepLength * Mathf.PI;
            float speed = dt > 0f ? moved / dt : 0f;
            walking = Mathf.Lerp(walking, Mathf.Clamp01(speed / 0.6f), 1f - Mathf.Exp(-8f * dt));

            settle = Mathf.MoveTowards(settle, 0f, dt * 1.2f);
            float settleWave = settle * settle * Mathf.Sin((1f - settle) * Mathf.PI * 3f);

            float breath = Mathf.Sin(time * breathRate * 2f * Mathf.PI);
            float df = time * driftFrequency;

            var position = new Vector3(Fbm(df, 0.31f), Fbm(df, 0.73f), 0f) * driftPosition
                           + Vector3.up * (breath * breathAmplitude + Mathf.Sin(stepPhase * 2f) * stepBob * walking);

            var angles = new Vector3(
                Fbm(df, 2.1f) * driftAngles.x - breath * 0.08f + settleWave * settleAngle,
                Fbm(df, 4.7f) * driftAngles.y,
                Fbm(df, 7.3f) * driftAngles.z + Mathf.Sin(stepPhase) * stepRoll * walking);

            float tf = time * tremorFrequency;
            angles += new Vector3(Mathf.PerlinNoise(tf, 11.1f) - 0.5f, Mathf.PerlinNoise(13.7f, tf) - 0.5f, 0f) * (2f * tremorAngle);

            swayTarget.localPosition = position * handheld;
            swayTarget.localRotation = Quaternion.Euler(angles * handheld);
        }

        /// <summary>Ruido suave en [-1, 1] con dos octavas: deriva orgánica, sin periodos visibles.</summary>
        private static float Fbm(float t, float seed) =>
            ((Mathf.PerlinNoise(t, seed) - 0.5f) * 2f + (Mathf.PerlinNoise(t * 2.3f, seed + 17f) - 0.5f)) / 1.5f;
    }
}
