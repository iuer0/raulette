using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Lacetania.Roulette
{
    public sealed class ItemAnimationPlayback : MonoBehaviour
    {
        public GameObject[] sources = new GameObject[4];
        public AnimationClip[] takes = new AnimationClip[4];
        private SmokingCues smoking;
        private GameObject instance;
        private GameObject holder;
        private Transform[] bones;
        private Vector3[] positions;
        private Quaternion[] rotations;
        private Vector3[] scales;
        private Renderer[] hidden;
        private GameObject actorObject;
        private bool actorWasActive;

        public bool Supports(ItemKind kind) => Index(kind) >= 0 && Index(kind)<sources.Length && Index(kind)<takes.Length && sources[Index(kind)] != null && takes[Index(kind)] != null;
        private static int Index(ItemKind kind) => kind == ItemKind.Lupa ? 0 : kind == ItemKind.Bebida ? 1 : kind == ItemKind.Pildoras ? 2 : kind == ItemKind.Porro ? 3 : -1;

        public IEnumerator Play(ItemKind kind, RaulAnimation actor, GameObject selected, Action onEffect, Action onReturn)
        {
            Cancel();
            int index = Index(kind);
            if (actor == null || index < 0) yield break;
            actorObject = actor.gameObject;
            actorWasActive = actorObject.activeSelf;
            actorObject.SetActive(true);
            actor.Sample(1);
            actor.ShowGun(false);
            holder = new GameObject("Animacion_objeto_en_uso");
            holder.transform.SetParent(actor.model, false);
            instance = Instantiate(sources[index], holder.transform, false);
            if(kind==ItemKind.Porro)smoking=new SmokingCues(actor,instance);
            foreach (var animation in instance.GetComponentsInChildren<Animation>()) animation.enabled = false;
            var targets = new Dictionary<string, Transform>();
            foreach (var bone in actor.model.GetComponentsInChildren<Transform>(true))
                if (!bone.IsChildOf(instance.transform)) targets[bone.name] = bone;
            var from = new List<Transform>();
            var to = new List<Transform>();
            foreach (var bone in instance.GetComponentsInChildren<Transform>())
                if ((bone.name.StartsWith("DEF-") || bone.name == "root") && targets.TryGetValue(bone.name, out var target))
                { from.Add(bone); to.Add(target); }
            bones = to.ToArray();
            positions = new Vector3[bones.Length];
            rotations = new Quaternion[bones.Length];
            scales = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                positions[i] = bones[i].localPosition;
                rotations[i] = bones[i].localRotation;
                scales[i] = bones[i].localScale;
            }
            hidden = selected != null ? selected.GetComponentsInChildren<Renderer>() : Array.Empty<Renderer>();
            var enabled = new List<Renderer>();
            foreach (var renderer in hidden)
                if (renderer.enabled) { enabled.Add(renderer); renderer.enabled = false; }
            hidden = enabled.ToArray();
            var clip = takes[index];
            clip.SampleAnimation(instance, 0f);
            var sourcePelvis = from.Find(b => b.name == "DEF-spine");
            if (sourcePelvis != null && targets.TryGetValue("DEF-spine", out var pelvis))
            {
                holder.transform.position += pelvis.position - sourcePelvis.position;
            }
            var props = instance.GetComponentsInChildren<MeshRenderer>();
            var primary = props.Length > 0 ? props[0] : null;
            foreach (var prop in props)
                if (prop.name == "Item_" + (index == 0 ? "Lupa" : index == 1 ? "Monster" : index==2 ? "Pildoras" : "Fumar"))
                    primary = prop;
            Vector3 pickupOffset = Vector3.zero;
            float pickupScale = 1;
            if (primary != null && hidden.Length > 0)
            {
                var bounds = hidden[0].bounds;
                foreach (var renderer in hidden) bounds.Encapsulate(renderer.bounds);
                pickupOffset = bounds.center - primary.bounds.center;
                pickupScale = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) /
                    Mathf.Max(primary.bounds.size.x, primary.bounds.size.y, primary.bounds.size.z);
            }
            var worldPositions = new Vector3[bones.Length];
            var worldRotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                worldPositions[i] = bones[i].position;
                worldRotations[i] = bones[i].rotation;
            }
            bool signalled = false;
            float cue = kind == ItemKind.Lupa ? 2.1f : kind == ItemKind.Bebida ? 3.6f : kind==ItemKind.Porro ? 51f/30f : 2.6f;
            float release = kind == ItemKind.Lupa ? 4.33f : kind == ItemKind.Bebida ? 5.42f : 3.54f;
            bool released = false;
            bool returning = false;
            var previousCenters = new Vector3[props.Length];
            for (int i = 0; i < props.Length; i++) previousCenters[i] = props[i].bounds.center;
            try
            {
                for (float time = 0; time <= clip.length; time += Time.deltaTime)
                {
                    clip.SampleAnimation(instance, time);
                    float weight = Mathf.SmoothStep(0, 1, time / .40f) *
                        (1 - Mathf.SmoothStep(0, 1, (time - clip.length + .42f) / .42f));
                    for (int i = 0; i < bones.Length; i++)
                    {
                        // FBX removes unused control parents differently for a rig-only take.
                        // World-space poses keep the deform bones aligned with their baked props.
                        bones[i].SetPositionAndRotation(Vector3.Lerp(worldPositions[i], from[i].position, weight),
                            Quaternion.Slerp(worldRotations[i], from[i].rotation, weight));
                    }
                    float pickup = 1 - Mathf.SmoothStep(0, 1, (time - .55f) / .9f);
                    foreach (var prop in props) prop.transform.position += pickupOffset * pickup;
                    if (primary != null && pickup > 0)
                    {
                        Vector3 center = primary.bounds.center;
                        primary.transform.localScale *= Mathf.Lerp(1f, pickupScale, pickup);
                        primary.transform.position += center - primary.bounds.center;
                    }
                    if(smoking!=null)smoking.OffsetPickup(pickupOffset*(pickup*weight));
                    else actor.OffsetItemHand(kind != ItemKind.Lupa, pickupOffset * (pickup * weight));
                    smoking?.SupportOnTable(weight);
                    smoking?.Advance(time);
                    if (kind!=ItemKind.Porro && !released && time >= release)
                    {
                        released = true;
                        for (int i = 0; i < props.Length; i++)
                        {
                            var prop = props[i];
                            prop.transform.SetParent(holder.transform, true);
                            var collider = prop.gameObject.AddComponent<BoxCollider>();
                            var mesh = prop.GetComponent<MeshFilter>().sharedMesh;
                            collider.center = mesh.bounds.center;
                            collider.size = mesh.bounds.size;
                            foreach (var bodyCollider in actor.GetComponentsInChildren<Collider>())
                                if (bodyCollider != collider) Physics.IgnoreCollision(collider, bodyCollider);
                            var body = prop.gameObject.AddComponent<Rigidbody>();
                            body.mass = .08f;
                            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                            body.interpolation = RigidbodyInterpolation.Interpolate;
                            body.linearVelocity = Vector3.ClampMagnitude((prop.bounds.center - previousCenters[i]) /
                                Mathf.Max(.001f, Time.deltaTime), 2.5f);
                            body.angularVelocity = actor.model.right * 2.4f + Vector3.up * 1.2f;
                        }
                    }
                    for (int i = 0; i < props.Length; i++) previousCenters[i] = props[i].bounds.center;
                    if (!signalled && time >= cue) { signalled = true; onEffect?.Invoke(); }
                    if (!returning && time >= clip.length - .58f) { returning = true; onReturn?.Invoke(); }
                    yield return null;
                }
                if (!signalled) onEffect?.Invoke();
                smoking?.LeaveExtinguishedProps(gameObject);
            }
            finally { Cancel(); }
        }

        public void Cancel()
        {
            smoking?.Dispose();smoking=null;
            if (bones != null)
                for (int i = 0; i < bones.Length; i++)
                    if (bones[i] != null)
                    {
                        bones[i].localPosition = positions[i];
                        bones[i].localRotation = rotations[i];
                        bones[i].localScale = scales[i];
                    }
            bones = null;
            if (hidden != null)
                foreach (var renderer in hidden) if (renderer != null) renderer.enabled = true;
            hidden = null;
            if (instance != null)
            {
                holder.SetActive(false);
                // Destroy is deferred until the end of the frame. Retire the
                // skeleton immediately so the next take cannot bind to its bones.
                holder.transform.SetParent(null, true);
                Destroy(holder);
                instance = null;
                holder = null;
            }
            if (actorObject != null)
            {
                actorObject.SetActive(actorWasActive);
                actorObject = null;
            }
        }

        private void OnDisable() => Cancel();
    }
}
