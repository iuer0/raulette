// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using UnityEngine;

namespace SemestreFinal.Gameplay
{
    /// <summary>
    /// Mirada de un personaje Humanoid (Mixamo) hacia un objetivo con el IK de Unity: gira sobre todo la cabeza
    /// y un poco el torso, sobre la animación que esté sonando. Se activa/desactiva con fundido suave.
    /// </summary>
    /// <remarks>Requiere "IK Pass" activado en la capa del Animator Controller.</remarks>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public class AnimatorLookAt : MonoBehaviour
    {
        [Tooltip("Vacío = la cámara principal.")]
        [SerializeField] private Transform target;
        [SerializeField, Range(0f, 1f)] private float bodyWeight = 0.2f;
        [SerializeField, Range(0f, 1f)] private float headWeight = 0.9f;
        [Tooltip("0 = sin límite, 1 = no gira. 0,5 ≈ giros naturales.")]
        [SerializeField, Range(0f, 1f)] private float clamp = 0.5f;
        [Tooltip("Rapidez del fundido al activar/desactivar (más bajo = más lento e inquietante).")]
        [SerializeField, Min(0.1f)] private float fadeSpeed = 1.5f;

        public Transform Target { get => target; set => target = value; }

        /// <summary>Activa o desactiva la mirada (con fundido).</summary>
        public bool Active { get; set; }

        private Animator animator;
        private float weight;

        private void Awake() => animator = GetComponent<Animator>();

        private void Update()
        {
            weight = Mathf.MoveTowards(weight, Active ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (target == null && Camera.main != null) target = Camera.main.transform;
            if (target == null || weight <= 0f)
            {
                animator.SetLookAtWeight(0f);
                return;
            }
            animator.SetLookAtWeight(weight, bodyWeight, headWeight, 0f, clamp);
            animator.SetLookAtPosition(target.position);
        }
    }
}
