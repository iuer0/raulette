// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using UnityEngine;

namespace SemestreFinal.Audio
{
    /// <summary>
    /// Sonido de palmada para el aplauso del profesor. Lo llaman los eventos de animación "Palmada" del clip
    /// (colocados donde las manos se juntan), así que va en el mismo objeto que el Animator.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public class ClapSound : MonoBehaviour
    {
        [Tooltip("Vacío = palmadas procedurales con eco de aula vacía.")]
        [SerializeField] private AudioClip[] clips = new AudioClip[0];
        [SerializeField, Range(0f, 0.2f)] private float pitchVariation = 0.06f;
        [SerializeField, Range(0f, 1f)] private float volume = 0.9f;

        /// <summary>Cada palmada que suena (clip, tono, volumen, posición). Lo usa el grabador de vídeo para el audio.</summary>
        public static event System.Action<AudioClip, float, float, Vector3> Played;

        [Tooltip("Estado del Animator del aplauso: fuera de él (o al salir de él con un fundido) no suena.")]
        [SerializeField] private string clapState = "Aplauso";

        private AudioSource source;
        private Animator animator;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            animator = GetComponent<Animator>();
            if (clips == null || clips.Length == 0)
                clips = new[] { ProceduralSfx.CreateClap(0), ProceduralSfx.CreateClap(1), ProceduralSfx.CreateClap(2) };
        }

        /// <summary>Evento de animación.</summary>
        public void Palmada()
        {
            if (source == null || clips.Length == 0) return;
            // Durante el fundido a otra animación el clip del aplauso sigue lanzando eventos, pero las manos ya no se juntan.
            if (animator != null && (animator.IsInTransition(0) || !animator.GetCurrentAnimatorStateInfo(0).IsName(clapState)))
                return;
            source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            var clip = clips[Random.Range(0, clips.Length)];
            source.PlayOneShot(clip, volume);
            Played?.Invoke(clip, source.pitch, volume, transform.position);
        }
    }
}
