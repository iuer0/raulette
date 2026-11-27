using System.Collections;
using UnityEngine;

namespace Lacetania.Roulette
{
    // Dirige los planos cortos de la mesa sin cambiar la cámara que recibe los clics.
    public sealed class TableCameraRig : MonoBehaviour
    {
        public const int RetroRendererIndex = 2;
        public Camera sceneCamera;
        public Transform[] seats = new Transform[2];
        private Coroutine travel;
        private Coroutine impact;
        private Vector3 impactRestPosition;
        private Quaternion impactRestRotation;
        private int currentSeat;
        private float normalFov;
        private bool hitView, wideHit;

        private void Awake() => normalFov = sceneCamera.fieldOfView;

        public void SetSeat(int player, bool immediate = false)
        {
            if (sceneCamera == null || seats == null || player < 0 || player >= seats.Length || seats[player] == null) return;
            currentSeat = player;
            hitView = false;
            if (immediate)
            {
                StopImpact();
                if (travel != null) StopCoroutine(travel);
                travel = null;
                sceneCamera.transform.SetPositionAndRotation(seats[player].position, seats[player].rotation);
                if (Application.isPlaying) sceneCamera.fieldOfView = normalFov;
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
            Vector3 at = new Vector3(0,1.45f,sign*1.05f);
            Vector3 look = new Vector3(0,1.19f,-sign*.34f);
            MoveTo(at, Quaternion.LookRotation(look - at, Vector3.up), .42f);
        }

        public void RaulAction(bool self)
        {
            if (sceneCamera == null) return;
            // A side view keeps the supplied full-body take, gun and target visible.
            Vector3 at = self ? new Vector3(-.78f,1.55f,.43f) : new Vector3(.73f,1.64f,1.56f);
            Vector3 look = self ? new Vector3(0,1.28f,1.08f) : new Vector3(0,1.13f,-.35f);
            MoveTo(at, Quaternion.LookRotation(look - at, Vector3.up), .36f);
        }

        public void CharacterAction(int shooter, bool self)
        {
            if (shooter == 1) { RaulAction(self); return; }
            if (sceneCamera == null) return;
            Vector3 at = self ? new Vector3(.78f,1.55f,-.43f) : new Vector3(-.73f,1.64f,-1.56f);
            Vector3 look = self ? new Vector3(0,1.28f,-1.08f) : new Vector3(0,1.13f,.35f);
            MoveTo(at, Quaternion.LookRotation(look - at, Vector3.up), .36f);
        }

        public void FocusHealth(Vector3 point) => Focus(point,.60f,.36f,.42f);

        public void ItemAction(RaulAnimation character)
        {
            if (character == null) return;
            Vector3 look = character.head.position - Vector3.up * .21f;
            Vector3 side = (character.rightUpperArm.position - character.leftUpperArm.position).normalized;
            Vector3 at = look + character.model.forward * .94f - side * .68f + Vector3.up * .16f;
            MoveTo(at, Quaternion.LookRotation(look - at), .45f, normalFov - 8f);
        }

        public void FocusHit(RaulAnimation character, Vector3 side, bool showFall = false)
        {
            hitView = true;
            wideHit = showFall;
            Vector3 shoulders = (character.rightUpperArm.position + character.leftUpperArm.position) * .5f;
            Vector3 look = shoulders - Vector3.up * .07f;
            Vector3 at = look + character.model.forward * 1.02f + side * .91f + Vector3.up * .38f;
            if (showFall)
            {
                look = shoulders - Vector3.up * .49f + side * .32f;
                at = look + character.model.forward * 1.18f + side * 1.48f + Vector3.up * .72f;
            }
            MoveTo(at, Quaternion.LookRotation(look - at, Vector3.up), showFall ? .55f : .62f,
                normalFov - (showFall ? 1f : 12f));
        }

        public void FocusDischarge(RaulAnimation character)
        {
            if (!hitView || !wideHit) return;
            Vector3 side = (character.rightUpperArm.position - character.leftUpperArm.position).normalized;
            FocusHit(character, side);
        }

        public void ShowDefeated(RaulAnimation character)
        {
            if (hitView) return;
            Vector3 side = (character.rightUpperArm.position - character.leftUpperArm.position).normalized;
            Vector3 head = character.head.position;
            Vector3 at = head + character.model.forward * 1.12f - side * .88f + Vector3.up * .25f;
            Vector3 look = head - Vector3.up * .48f;
            MoveTo(at, Quaternion.LookRotation(look - at, Vector3.up), .85f);
        }

        public void RecoverFromHit(float seconds)
        {
            hitView = false;
            MoveTo(seats[currentSeat].position, seats[currentSeat].rotation, seconds);
        }

        public void ResetHit()
        {
            if (hitView || !Mathf.Approximately(sceneCamera.fieldOfView, normalFov)) RecoverFromHit(.48f);
        }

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

        private void MoveTo(Vector3 position, Quaternion rotation, float seconds, float? fov = null)
        {
            StopImpact();
            if (travel != null) StopCoroutine(travel);
            travel = StartCoroutine(Travel(position, rotation, seconds, fov ?? normalFov));
        }

        private IEnumerator Travel(Vector3 to, Quaternion rotation, float seconds, float toFov)
        {
            Transform eye = sceneCamera.transform;
            Vector3 from = eye.position;
            Quaternion start = eye.rotation;
            float fromFov = sceneCamera.fieldOfView;
            float elapsed = 0;
            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / seconds));
                eye.SetPositionAndRotation(Vector3.Lerp(from, to, t), Quaternion.Slerp(start, rotation, t));
                sceneCamera.fieldOfView = Mathf.Lerp(fromFov, toFov, t);
                yield return null;
            }
            eye.SetPositionAndRotation(to, rotation);
            sceneCamera.fieldOfView = toFov;
            travel = null;
        }
    }
}
