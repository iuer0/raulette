using System.Collections;
using UnityEngine;

namespace Lacetania.Roulette
{
    // Dirige los planos cortos de la mesa sin cambiar la cámara que recibe los clics.
    public sealed class TableCameraRig : MonoBehaviour
    {
        public Camera sceneCamera;
        public Transform[] seats = new Transform[2];
        private Coroutine travel;
        private Coroutine impact;
        private Vector3 impactRestPosition;
        private Quaternion impactRestRotation;
        private int currentSeat;

        public void SetSeat(int player, bool immediate = false)
        {
            if (sceneCamera == null || seats == null || player < 0 || player >= seats.Length || seats[player] == null) return;
            currentSeat = player;
            if (immediate)
            {
                StopImpact();
                if (travel != null) StopCoroutine(travel);
                travel = null;
                sceneCamera.transform.SetPositionAndRotation(seats[player].position, seats[player].rotation);
            }
            else MoveTo(seats[player].position, seats[player].rotation, .48f);
        }

        public void Focus(Vector3 point, float distance = 1.05f, float height = .48f, float seconds = .38f)
        {
            if (sceneCamera == null || seats == null || seats[currentSeat] == null) return;
            Vector3 fromSeat = seats[currentSeat].position - point;
            fromSeat.y = 0;
            if (fromSeat.sqrMagnitude < .01f) fromSeat = Vector3.back;
            Vector3 at = point + fromSeat.normalized * distance + Vector3.up * height;
            MoveTo(at, Quaternion.LookRotation(point - at, Vector3.up), seconds);
        }

        public void Aim(int player)
        {
            if (sceneCamera == null || seats == null || seats[player] == null) return;
            currentSeat = player;
            float sign = player == 0 ? -1f : 1f;
            Vector3 at = new Vector3(0, 2.03f, sign * 2.43f);
            Vector3 look = new Vector3(0, 1.02f, -sign * .30f);
            MoveTo(at, Quaternion.LookRotation(look - at, Vector3.up), .42f);
        }

        public void FocusHealth(Vector3 point) => Focus(point, 1.35f, .72f, .42f);

        public void SelfImpact()
        {
            if (sceneCamera == null) return;
            StopImpact();
            impact = StartCoroutine(ShakeImpact());
        }

        private IEnumerator ShakeImpact()
        {
            Transform eye = sceneCamera.transform;
            impactRestPosition = eye.position;
            impactRestRotation = eye.rotation;
            const float seconds = .34f;
            for (float elapsed = 0; elapsed < seconds; elapsed += Time.deltaTime)
            {
                float t = elapsed / seconds;
                float fade = 1f - t;
                Vector3 offset = eye.right * (Mathf.Sin(elapsed * 61f) * .045f * fade)
                               + Vector3.up * (-.065f * Mathf.Sin(t * Mathf.PI) +
                                               Mathf.Sin(elapsed * 48f) * .026f * fade);
                Quaternion tilt = impactRestRotation * Quaternion.Euler(
                    Mathf.Sin(elapsed * 44f) * .8f * fade, 0,
                    Mathf.Sin(elapsed * 52f) * 1.1f * fade);
                eye.SetPositionAndRotation(impactRestPosition + offset, tilt);
                yield return null;
            }
            eye.SetPositionAndRotation(impactRestPosition, impactRestRotation);
            impact = null;
        }

        private void StopImpact()
        {
            if (impact == null) return;
            StopCoroutine(impact);
            impact = null;
            if (sceneCamera != null)
                sceneCamera.transform.SetPositionAndRotation(impactRestPosition, impactRestRotation);
        }

        private void MoveTo(Vector3 position, Quaternion rotation, float seconds)
        {
            StopImpact();
            if (travel != null) StopCoroutine(travel);
            travel = StartCoroutine(Travel(position, rotation, seconds));
        }

        private IEnumerator Travel(Vector3 to, Quaternion rotation, float seconds)
        {
            Transform eye = sceneCamera.transform;
            Vector3 from = eye.position;
            Quaternion start = eye.rotation;
            float elapsed = 0;
            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / seconds));
                eye.SetPositionAndRotation(Vector3.Lerp(from, to, t), Quaternion.Slerp(start, rotation, t));
                yield return null;
            }
            eye.SetPositionAndRotation(to, rotation);
            travel = null;
        }
    }
}
