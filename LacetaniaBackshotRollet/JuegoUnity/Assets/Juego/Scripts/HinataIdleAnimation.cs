using UnityEngine;

namespace Lacetania.Roulette
{
    // Animación provisional para el modelo estático: respira sin retirar las manos de la mesa.
    public sealed class HinataIdleAnimation : MonoBehaviour
    {
        public Transform visual;
        private Vector3 restPosition;
        private Quaternion restRotation;

        private void Awake()
        {
            if (visual == null) return;
            restPosition = visual.localPosition;
            restRotation = visual.localRotation;
        }

        private void Update()
        {
            if (visual == null) return;
            float breath = Mathf.Sin(Time.time * 1.35f);
            visual.localPosition = restPosition + Vector3.up * (.0035f * breath);
            visual.localRotation = restRotation * Quaternion.Euler(.25f * breath, 0,
                                                                   .13f * Mathf.Sin(Time.time * .67f));
        }

        private void OnDisable()
        {
            if (visual != null) visual.SetLocalPositionAndRotation(restPosition, restRotation);
        }
    }
}
