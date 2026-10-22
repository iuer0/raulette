// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using UnityEngine;
using UnityEngine.InputSystem;

namespace SemestreFinal.Gameplay
{
    /// <summary>
    /// Cámara de juego sentado (primera persona, a lo Buckshot Roulette): se mira alrededor con ratón o stick derecho,
    /// pero con límites (no se puede dar la vuelta) y, al soltar, la vista vuelve despacio al frente (al rival).
    /// </summary>
    /// <remarks>
    /// Va en la misma cámara que <see cref="SeatIntro"/> y solo actúa cuando la intro ha terminado.
    /// La posición la sigue llevando SeatIntro (respiración); aquí solo se toca la rotación.
    /// </remarks>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)] // Después de SeatIntro.
    public class SeatedLook : MonoBehaviour
    {
        [SerializeField] private SeatIntro intro;

        [Header("Límites (grados respecto a mirar al frente)")]
        [SerializeField] private float maxYaw = 55f;
        [Tooltip("Hacia abajo (mirar la mesa).")]
        [SerializeField] private float maxPitchDown = 35f;
        [Tooltip("Hacia arriba.")]
        [SerializeField] private float maxPitchUp = 15f;

        [Header("Respuesta")]
        [SerializeField] private float mouseSensitivity = 0.08f;
        [SerializeField] private float stickSpeed = 90f;
        [Tooltip("Suavizado del movimiento (más alto = más pesado).")]
        [SerializeField, Range(0f, 0.3f)] private float smoothing = 0.12f;
        [Tooltip("Segundos sin mover antes de volver al frente (0 = nunca vuelve).")]
        [SerializeField] private float recenterDelay = 2.5f;
        [SerializeField] private float recenterSpeed = 0.6f;
        [SerializeField] private bool lockCursor = true;

        private Quaternion forward;
        private Vector2 target, current, velocity;
        private float idleTime;
        private bool active;

        private void OnEnable()
        {
            if (intro != null) intro.onFinished.AddListener(Begin);
            if (intro == null || !intro.IsPlaying) Begin();
        }

        private void OnDisable()
        {
            if (intro != null) intro.onFinished.RemoveListener(Begin);
            if (active && lockCursor) Cursor.lockState = CursorLockMode.None;
            active = false;
        }

        /// <summary>Empieza a mirar libremente desde la rotación actual (la pose sentado).</summary>
        public void Begin()
        {
            forward = transform.rotation;
            target = current = velocity = Vector2.zero;
            active = true;
            if (lockCursor)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void LateUpdate()
        {
            if (!active || (intro != null && intro.IsPlaying)) return;
            float dt = Time.unscaledDeltaTime;

            Vector2 input = Vector2.zero;
            var mouse = Mouse.current;
            if (mouse != null) input += mouse.delta.ReadValue() * mouseSensitivity;
            var gamepad = Gamepad.current;
            if (gamepad != null) input += gamepad.rightStick.ReadValue() * stickSpeed * dt;

            if (input.sqrMagnitude > 0.0001f)
            {
                idleTime = 0f;
                target.x = Mathf.Clamp(target.x + input.x, -maxYaw, maxYaw);
                target.y = Mathf.Clamp(target.y - input.y, -maxPitchUp, maxPitchDown);
            }
            else if (recenterDelay > 0f && (idleTime += dt) > recenterDelay)
            {
                target = Vector2.Lerp(target, Vector2.zero, 1f - Mathf.Exp(-recenterSpeed * dt));
            }

            current = Vector2.SmoothDamp(current, target, ref velocity, smoothing, Mathf.Infinity, dt);
            // Yaw alrededor del eje vertical del mundo; pitch alrededor del eje lateral de la cámara.
            transform.rotation = Quaternion.Euler(0f, current.x, 0f) * forward * Quaternion.Euler(current.y, 0f, 0f);
        }
    }
}
