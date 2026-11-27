using System.Collections;
using UnityEngine;

namespace Lacetania.Roulette
{
    public sealed class PlayerHitEffect : MonoBehaviour
    {
        public Material sparkMaterial;
        public bool isVehicle;
        public Transform chair;
        public DefibrillatorSequence defibrillator;
        private Vector3 restPosition, chairPosition, pivot;
        private Quaternion restRotation, chairRotation;
        public bool Collapsed { get; private set; }

        private void Awake()
        {
            restPosition = transform.position;
            restRotation = transform.rotation;
            if (chair == null) return;
            chairPosition = chair.position;
            chairRotation = chair.rotation;
            // Rear feet form the common pivot. Body and chair keep their relative pose.
            pivot = chairPosition + Vector3.forward * (Mathf.Sign(restPosition.z) * .20f);
        }

        public void ResetPose()
        {
            StopAllCoroutines();
            Collapsed = false;
            transform.SetPositionAndRotation(restPosition, restRotation);
            if (chair != null) chair.SetPositionAndRotation(chairPosition, chairRotation);
            if (defibrillator != null) defibrillator.ResetSequence();
        }

        private void Pose(float angle)
        {
            Quaternion tilt = Quaternion.Euler(Mathf.Sign(restPosition.z) * angle, 0, 0);
            transform.SetPositionAndRotation(pivot + tilt * (restPosition - pivot), tilt * restRotation);
            if (chair != null)
                chair.SetPositionAndRotation(pivot + tilt * (chairPosition - pivot), tilt * chairRotation);
        }

        internal IEnumerator Play(bool survives, RoomLighting room, System.Action<float> relax = null,
            System.Action<float> recoverCamera = null)
        {
            const float dark = .40f;
            const float restTilt = 7.5f;
            var actor = GetComponent<RaulAnimation>();
            for (float elapsed = 0; elapsed < .49f; elapsed += Time.deltaTime)
            {
                // A sharp impulse followed by the weight settling into the chair.
                float rise = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / .13f));
                float settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.13f, .49f, elapsed));
                Pose(Mathf.Lerp(0, 12f, rise) - (12f - restTilt) * settle);
                relax?.Invoke(Mathf.SmoothStep(0, 1, elapsed / .49f));
                room.SetLevel(Mathf.Lerp(1, dark, Mathf.SmoothStep(0, 1, elapsed / .72f)));
                yield return null;
            }
            Pose(restTilt);
            relax?.Invoke(1);
            var limp = actor != null ? actor.PrepareLimpPose() : null;
            for (float elapsed = 0; elapsed < .50f; elapsed += Time.deltaTime)
            {
                limp?.Invoke(Mathf.SmoothStep(0, 1, elapsed / .50f) * .85f);
                room.SetLevel(Mathf.Lerp(1, dark, Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed + .49f) / .72f))));
                yield return null;
            }
            limp?.Invoke(.85f);
            room.SetLevel(dark);
            if (defibrillator != null)
            {
                yield return defibrillator.Deploy();
                defibrillator.BeginDischarge();
            }
            const float recovery = 1.16f;
            if (survives) recoverCamera?.Invoke(recovery);
            for (float elapsed = 0; elapsed < .30f; elapsed += Time.deltaTime)
            {
                float envelope = Mathf.Sin(Mathf.PI * elapsed / .30f);
                float pulse = envelope * (.72f + .28f * Mathf.Sin(elapsed * 45f));
                Pose(restTilt + 2.5f * pulse);
                limp?.Invoke(.85f - .48f * pulse);
                if (defibrillator != null) defibrillator.HoldContact(pulse);
                room.SetLevel(Mathf.Lerp(dark, survives ? 1f : .64f, Mathf.SmoothStep(0, 1, elapsed / recovery)));
                yield return null;
            }
            Pose(restTilt);
            limp?.Invoke(.85f);
            var retract = defibrillator != null ? defibrillator.Retract() : null;
            for (float elapsed = .30f; elapsed < recovery; elapsed += Time.deltaTime)
            {
                if (retract != null && !retract.MoveNext()) retract = null;
                float weight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.30f, recovery, elapsed));
                Pose(Mathf.Lerp(restTilt, survives ? 0 : restTilt, weight));
                limp?.Invoke(Mathf.Lerp(.85f, survives ? 0 : 1, weight));
                room.SetLevel(Mathf.Lerp(dark, survives ? 1f : .64f, Mathf.SmoothStep(0, 1, elapsed / recovery)));
                yield return null;
            }
            room.SetLevel(survives ? 1 : .64f);
            limp?.Invoke(survives ? 0 : 1);
            Collapsed = !survives;
            if (survives) ResetPose();
        }
    }
}
