// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using UnityEngine;

namespace SemestreFinal.Lighting
{
    /// <summary>
    /// Polvo en suspensión que solo se ve dentro de la luz de una fuente concreta (sección G: la luz manda).
    /// Su opacidad sigue a la fuente: si el tubo parpadea o se apaga, el polvo desaparece con él.
    /// </summary>
    /// <remarks>
    /// Va en un <see cref="ParticleSystem"/> con material aditivo sin iluminación. Instancia su material
    /// para poder variar la opacidad por separado; son pocos sistemas, así que el coste es asumible.
    /// </remarks>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ParticleSystem))]
    public class LightDust : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Fluorescente del que hereda el parpadeo. Si está vacío se usa la luz de abajo.")]
        [SerializeField] private FluorescentFlicker flicker;
        [SerializeField] private Light sourceLight;
        [Tooltip("Intensidad de la luz que corresponde a polvo con opacidad completa.")]
        [SerializeField, Min(0.001f)] private float referenceIntensity = 1f;

        private ParticleSystemRenderer particleRenderer;
        private Material material;
        private Color baseColor;

        private void Awake()
        {
            particleRenderer = GetComponent<ParticleSystemRenderer>();
            if (particleRenderer.sharedMaterial == null) return;
            material = particleRenderer.material;
            baseColor = material.GetColor(BaseColorId);
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }

        private void LateUpdate()
        {
            if (material == null) return;

            float level;
            if (flicker != null) level = flicker.CurrentLevel;
            else if (sourceLight != null) level = sourceLight.enabled ? sourceLight.intensity / referenceIntensity : 0f;
            else level = 1f;

            var c = baseColor;
            c.a *= Mathf.Clamp01(level);
            material.SetColor(BaseColorId, c);
        }
    }
}
