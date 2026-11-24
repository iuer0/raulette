// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using UnityEngine;

namespace SemestreFinal.Gameplay
{
    /// <summary>
    /// Gira una cabeza para seguir a un objetivo (por defecto, la cámara del jugador) dentro de unos límites
    /// naturales y con retraso: un seguimiento lento y constante resulta más inquietante que uno instantáneo.
    /// </summary>
    /// <remarks>
    /// Va en la pieza de la cabeza, con el pivote en la base del cuello. La pose de partida (la del modelo)
    /// es "mirando al frente": los giros se miden desde ella, así que no hace falta un rig.
    /// </remarks>
    [DisallowMultipleComponent]
    public class HeadTracker : MonoBehaviour
    {
        [Tooltip("Vacío = la cámara principal.")]
        [SerializeField] private Transform target;
        [Tooltip("Hacia dónde mira la cara en el espacio local de la cabeza.")]
        [SerializeField] private Vector3 localForward = Vector3.forward;
        [SerializeField, Range(0f, 120f)] private float maxYaw = 70f;
        [SerializeField, Range(0f, 60f)] private float maxPitch = 25f;
        [Tooltip("Rapidez con la que alcanza al objetivo. Bajo = lento e inquietante.")]
        [SerializeField, Min(0.1f)] private float responsiveness = 2.2f;

        public Transform Target { get => target; set => target = value; }

        private Quaternion restLocal;
        private float yaw, pitch;

        private void Awake() => restLocal = transform.localRotation;

        private void LateUpdate()
        {
            if (target == null && Camera.main != null) target = Camera.main.transform;
            if (target == null) return;

            var parentRotation = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
            var rest = parentRotation * restLocal;
            var up = parentRotation * Vector3.up;
            var forward = Vector3.ProjectOnPlane(rest * localForward, up).normalized;
            var right = Vector3.Cross(up, forward);

            var toTarget = target.position - transform.position;
            var flat = Vector3.ProjectOnPlane(toTarget, up);
            float desiredYaw = Mathf.Clamp(Vector3.SignedAngle(forward, flat, up), -maxYaw, maxYaw);
            float desiredPitch = Mathf.Clamp(-Mathf.Atan2(Vector3.Dot(toTarget, up), flat.magnitude) * Mathf.Rad2Deg, -maxPitch, maxPitch);

            float k = 1f - Mathf.Exp(-responsiveness * Time.unscaledDeltaTime);
            yaw = Mathf.Lerp(yaw, desiredYaw, k);
            pitch = Mathf.Lerp(pitch, desiredPitch, k);

            var yawed = Quaternion.AngleAxis(yaw, up);
            transform.rotation = yawed * Quaternion.AngleAxis(pitch, yawed * right) * rest;
        }
    }
}
