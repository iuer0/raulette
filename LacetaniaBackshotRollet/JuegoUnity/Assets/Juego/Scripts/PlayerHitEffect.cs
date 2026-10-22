using System.Collections;
using UnityEngine;

namespace Lacetania.Roulette
{
    // Caída, descarga y recuperación del personaje alcanzado por una bala real.
    public sealed class PlayerHitEffect : MonoBehaviour
    {
        public Material sparkMaterial;
        public bool isVehicle;
        private Vector3 restPosition;
        private Quaternion restRotation;

        private void Awake()
        {
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
        }

        public void ResetPose()
        {
            transform.SetLocalPositionAndRotation(restPosition, restRotation);
        }

        public IEnumerator Play(bool survives)
        {
            Vector3 fallen = restPosition + Vector3.down * (isVehicle ? .10f : .42f) +
                             Vector3.forward * (Mathf.Sign(restPosition.z) * (isVehicle ? .08f : .24f));
            Quaternion fallenRotation = restRotation * Quaternion.Euler(Mathf.Sign(restPosition.z) *
                                                                         (isVehicle ? 14f : 52f), 0, 0);
            for (float elapsed = 0; elapsed < .32f; elapsed += Time.deltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed / .32f);
                transform.SetLocalPositionAndRotation(Vector3.Lerp(restPosition, fallen, t),
                    Quaternion.Slerp(restRotation, fallenRotation, t));
                yield return null;
            }
            transform.SetLocalPositionAndRotation(fallen, fallenRotation);
            yield return new WaitForSeconds(.25f);

            var discharge = new GameObject("Descarga_reanimacion").transform;
            discharge.SetParent(transform, false);
            var light = discharge.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(.28f, .80f, 1f);
            light.range = 1.6f;
            light.intensity = 0;
            light.shadows = LightShadows.None;
            discharge.localPosition = new Vector3(0, isVehicle ? .43f : .75f, 0);
            var bolts = new LineRenderer[4];
            for (int i = 0; i < bolts.Length; i++)
            {
                var bolt = new GameObject("Arco_electrico_" + (i + 1)).AddComponent<LineRenderer>();
                bolt.transform.SetParent(discharge, false);
                bolt.useWorldSpace = false;
                bolt.positionCount = 5;
                bolt.startWidth = .018f;
                bolt.endWidth = .007f;
                bolt.numCapVertices = 2;
                bolt.sharedMaterial = sparkMaterial;
                bolt.startColor = new Color(.56f, .94f, 1f);
                bolt.endColor = new Color(.08f, .57f, 1f);
                bolts[i] = bolt;
            }

            for (float elapsed = 0; elapsed < .47f; elapsed += Time.deltaTime)
            {
                float fade = Mathf.Sin(Mathf.PI * elapsed / .47f);
                light.intensity = Mathf.Max(0, fade * (2.0f + .6f * Mathf.Sin(elapsed * 72f)));
                transform.localPosition = fallen + Vector3.right * (Mathf.Sin(elapsed * 68f) * .025f * fade);
                for (int i = 0; i < bolts.Length; i++)
                {
                    float a = (i + elapsed * 5f) * Mathf.PI * .5f;
                    for (int point = 0; point < 5; point++)
                    {
                        float h = -.48f + point * .24f;
                        float wiggle = point == 0 || point == 4 ? 0 : Random.Range(-.13f, .13f);
                        bolts[i].SetPosition(point, new Vector3(Mathf.Cos(a) * (.30f + wiggle), h,
                            Mathf.Sin(a) * (.24f + wiggle)));
                    }
                }
                yield return null;
            }
            Destroy(discharge.gameObject);
            transform.SetLocalPositionAndRotation(fallen, fallenRotation);
            if (!survives) yield break;

            for (float elapsed = 0; elapsed < .48f; elapsed += Time.deltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed / .48f);
                transform.SetLocalPositionAndRotation(Vector3.Lerp(fallen, restPosition, t),
                    Quaternion.Slerp(fallenRotation, restRotation, t));
                yield return null;
            }
            ResetPose();
        }
    }
}
