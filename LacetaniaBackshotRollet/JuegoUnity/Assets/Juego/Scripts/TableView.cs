using System;
using System.Collections;
using UnityEngine;

namespace Lacetania.Roulette
{
    // Animaciones provisionales legibles, sin depender de clips externos.
    public sealed class TableView : MonoBehaviour
    {
        public Transform gun;
        public Transform gunModel;
        public Transform[] players = new Transform[2];
        public Transform firstPersonArms;
        public Transform muzzleFlash;
        public Light flashLight;
        public Transform[] bulletProps;
        public Material liveShellMaterial;
        public Material blankShellMaterial;
        public Camera tableCamera;
        public Transform[] seats = new Transform[2];
        public TableCameraRig cameraRig;
        public SelfHitOverlay selfHitOverlay;
        public Transform[] lifeTokens;
        public Transform[] lifeBars = new Transform[2];
        public WorldHotspot[] itemSlots;
        public GameObject[] itemModels;
        public Material[] itemMaterials;
        public Material pillsCapMaterial;
        public Material pillsLabelMaterial;
        public Material pillMaterial;
        public Material phoneButtonMaterial;
        public Material magnifierMetalMaterial;
        public Material magnifierLensMaterial;
        public Material jointFilterMaterial;
        public Material jointTipMaterial;
        public Material jointBandMaterial;
        private Vector3 gunHome;
        private Quaternion gunRotation;
        private static readonly Quaternion ModelRestRotation = Quaternion.Euler(0, 0, 88f);
        private Coroutine active;
        private int seatIndex = -1;
        private bool showingLoadPreview;

        private void Awake()
        {
            if (gun != null) { gunHome = gun.localPosition; gunRotation = gun.localRotation; }
            if (gunModel != null) gunModel.localRotation = ModelRestRotation;
            if (muzzleFlash != null) muzzleFlash.gameObject.SetActive(false);
            if (flashLight != null) flashLight.enabled = false;
        }

        public void Fire(int shooter, int target, bool live, int healthAfter, Action onShot, Action onFinished)
        {
            if (active != null) StopCoroutine(active);
            active = StartCoroutine(FireMotion(shooter, target, live, healthAfter, onShot, onFinished));
        }

        public void ResetFigures()
        {
            foreach (var figure in players)
                if (figure != null && figure.TryGetComponent<PlayerHitEffect>(out var effect)) effect.ResetPose();
        }

        public void Manipulate()
        {
            if (active != null) StopCoroutine(active);
            active = StartCoroutine(ManipulateMotion());
        }

        public void SetAmmo(MatchState state)
        {
            if (bulletProps == null || state == null) return;
            int count = state.magazine.Count;
            int live = 0;
            foreach (var shell in state.magazine) if (shell == Shell.Live) live++;
            // Las balas expuestas indican la cantidad de cada tipo, sin mostrar el orden del cargador.
            for (int i = 0; i < bulletProps.Length; i++)
            {
                if (bulletProps[i] == null) continue;
                bulletProps[i].gameObject.SetActive(showingLoadPreview && i < count);
                if (!showingLoadPreview || i >= count) continue;
                Material material = i < live ? liveShellMaterial : blankShellMaterial;
                if (material == null) continue;
                foreach (var renderer in bulletProps[i].GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterial = material;
            }
        }

        public void ShowLoadPreview(MatchState state)
        {
            showingLoadPreview = true;
            SetAmmo(state);
        }

        public void HideLoadPreview()
        {
            showingLoadPreview = false;
            if (bulletProps == null) return;
            foreach (var shell in bulletProps)
                if (shell != null) shell.gameObject.SetActive(false);
        }

        public void SetSeat(int player)
        {
            if (tableCamera == null || seats == null || player < 0 || player >= seats.Length || seats[player] == null) return;
            if (cameraRig != null && seatIndex != player) cameraRig.SetSeat(player, seatIndex < 0 || !Application.isPlaying);
            else if (cameraRig == null) tableCamera.transform.SetPositionAndRotation(seats[player].position, seats[player].rotation);
            seatIndex = player;
            if (players != null)
                for (int i = 0; i < players.Length; i++)
                    if (players[i] != null) players[i].gameObject.SetActive(i != player);
            if (firstPersonArms != null) firstPersonArms.gameObject.SetActive(player == 0);
        }

        public void RefreshHealth(MatchState state)
        {
            if (state == null || lifeTokens == null) return;
            for (int player = 0; player < 2; player++)
                for (int i = 0; i < 6; i++)
                {
                    int index = player * 6 + i;
                    if (index < lifeTokens.Length && lifeTokens[index] != null)
                        lifeTokens[index].gameObject.SetActive(i < state.players[player].health);
                }
        }

        public void Aim(int shooter)
        {
            if (active != null) StopCoroutine(active);
            if (cameraRig != null) cameraRig.Aim(shooter);
            active = StartCoroutine(AimMotion(shooter));
        }

        public void ReturnOverview()
        {
            if (active != null) StopCoroutine(active);
            if (cameraRig != null && seatIndex >= 0) cameraRig.SetSeat(seatIndex);
            active = StartCoroutine(ManipulateMotion());
        }

        public void FocusItem(Vector3 point)
        {
            if (cameraRig != null) cameraRig.Focus(point + Vector3.up * .10f, .74f, .55f, .38f);
        }

        public void FocusHealth(int player)
        {
            if (cameraRig != null && lifeBars != null && player >= 0 && player < lifeBars.Length && lifeBars[player] != null)
                cameraRig.FocusHealth(lifeBars[player].position + Vector3.up * .07f);
        }

        public void PresentReload()
        {
            if (cameraRig != null && gun != null) cameraRig.Focus(gun.position + Vector3.up * .1f, 1.20f, .88f, .42f);
            Manipulate();
        }

        public void RefreshItems(MatchState state)
        {
            if (itemSlots == null || state == null) return;
            foreach (var slot in itemSlots)
            {
                if (slot == null) continue;
                bool present = slot.index < state.players[slot.owner].items.Count;
                slot.gameObject.SetActive(present);
                if (slot.modelInstance != null) Destroy(slot.modelInstance);
                slot.modelInstance = null;
                if (!present) continue;
                ItemKind kind = state.players[slot.owner].items[slot.index];
                if (slot.modelAnchor == null) continue;
                if (itemModels == null || (int)kind >= itemModels.Length || itemModels[(int)kind] == null)
                {
                    slot.modelInstance = ProvisionalModel(kind, slot.modelAnchor);
                    continue;
                }
                var model = Instantiate(itemModels[(int)kind], slot.modelAnchor);
                model.name = Label(kind);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = kind == ItemKind.Esposas
                    ? Quaternion.Euler(90, 0, 0)
                    : kind == ItemKind.Porro ? Quaternion.Euler(77, 55, 0) : Quaternion.identity;
                foreach (var importedLight in model.GetComponentsInChildren<Light>(true)) importedLight.enabled = false;
                foreach (var importedCamera in model.GetComponentsInChildren<Camera>(true)) importedCamera.enabled = false;
                var renderers = model.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    var bounds = renderers[0].bounds;
                    foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                    float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                    float displaySize = kind == ItemKind.Porro ? .29f : .32f;
                    if (largest > .0001f) model.transform.localScale *= displaySize / largest;
                    renderers = model.GetComponentsInChildren<Renderer>();
                    bounds = renderers[0].bounds;
                    foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                    model.transform.position += slot.modelAnchor.position - bounds.center + Vector3.up * bounds.extents.y;
                    foreach (var renderer in renderers)
                    {
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        if (kind == ItemKind.Porro && renderer.name.IndexOf("Label", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            renderer.enabled = false;
                            continue;
                        }
                        Material chosen = ItemMaterial(kind, renderer);
                        if (chosen != null) renderer.sharedMaterial = chosen;
                    }
                }
                slot.modelInstance = model;
            }
        }

        private void DressJoint(GameObject model)
        {
            // El modelo OBJ proporcionado está orientado a lo largo de Z.
            // Se conserva su malla y UV, y se reemplaza la banda de puro por detalles de porro.
            JointPart("Boquilla_color_cartón", PrimitiveType.Cylinder, model.transform,
                      new Vector3(0, .27f, -.51f), new Vector3(.145f, .11f, .145f),
                      Quaternion.Euler(90, 0, 0), jointFilterMaterial);
            JointPart("Banda_de_papel", PrimitiveType.Cylinder, model.transform,
                      new Vector3(0, .27f, -.395f), new Vector3(.15f, .018f, .15f),
                      Quaternion.Euler(90, 0, 0), jointBandMaterial);
            JointPart("Punta_hierba", PrimitiveType.Sphere, model.transform,
                      new Vector3(0, .27f, .67f), new Vector3(.125f, .125f, .095f),
                      Quaternion.identity, jointTipMaterial);
        }

        private static void JointPart(string name, PrimitiveType shape, Transform parent,
                                      Vector3 localPosition, Vector3 localScale, Quaternion localRotation, Material material)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.SetLocalPositionAndRotation(localPosition, localRotation);
            part.transform.localScale = localScale;
            part.GetComponent<Collider>().enabled = false;
            if (material != null) part.GetComponent<Renderer>().sharedMaterial = material;
        }

        private Material ItemMaterial(ItemKind kind, Renderer renderer)
        {
            string name = renderer.name.ToLowerInvariant();
            if (kind == ItemKind.Pildoras)
            {
                if (name == "cap") return pillsCapMaterial;
                if (name == "label") return pillsLabelMaterial;
                if (name.StartsWith("sphere")) return pillMaterial;
            }
            if (kind == ItemKind.Telefono && name.Contains("button")) return phoneButtonMaterial;
            if (kind == ItemKind.Lupa)
            {
                if (name == "lente") return magnifierLensMaterial;
                if (name.Contains("detalhe")) return magnifierMetalMaterial;
            }
            return itemMaterials != null && (int)kind < itemMaterials.Length ? itemMaterials[(int)kind] : null;
        }

        private GameObject ProvisionalModel(ItemKind kind, Transform anchor)
        {
            var root = new GameObject(kind.ToString());
            root.transform.SetParent(anchor, false);
            if (kind == ItemKind.Esposas)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    var cuff = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    cuff.name = "Aro_esposa"; cuff.transform.SetParent(root.transform, false);
                    cuff.transform.localPosition = new Vector3(i * .070f, .065f, 0);
                    cuff.transform.localScale = new Vector3(.073f, .023f, .073f);
                    if (itemMaterials != null && itemMaterials[(int)kind] != null) cuff.GetComponent<Renderer>().sharedMaterial = itemMaterials[(int)kind];
                }
            }
            else
            {
                var joint = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                joint.name = "Porro_de_papel"; joint.transform.SetParent(root.transform, false);
                joint.transform.localPosition = new Vector3(0, .082f, 0);
                joint.transform.localRotation = Quaternion.Euler(0, 0, 78);
                joint.transform.localScale = new Vector3(.027f, .15f, .027f);
                if (itemMaterials != null && itemMaterials[(int)kind] != null) joint.GetComponent<Renderer>().sharedMaterial = itemMaterials[(int)kind];
            }
            return root;
        }

        private static string Label(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.Adrenalina: return "ADRENALINA";
                case ItemKind.Bebida: return "BEBIDA";
                case ItemKind.Esposas: return "ESPOSAS";
                case ItemKind.Lupa: return "LUPA";
                case ItemKind.Pildoras: return "PÍLDORAS";
                case ItemKind.Telefono: return "TELÉFONO";
                default: return "CIGARRILLO";
            }
        }


        private IEnumerator AimMotion(int shooter)
        {
            if (gun == null) yield break;
            Vector3 from = gun.localPosition;
            Quaternion fromRotation = gun.localRotation;
            Quaternion modelFrom = gunModel != null ? gunModel.localRotation : Quaternion.identity;
            float sign = shooter == 0 ? -1f : 1f;
            Vector3 to = gunHome + new Vector3(0, .32f, sign * .38f);
            Vector3 enemy = players[1 - shooter].position + Vector3.up * 1.0f;
            Quaternion aim = Quaternion.LookRotation(enemy - to, Vector3.up);
            for (float elapsed = 0; elapsed < .42f; elapsed += Time.deltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed / .42f);
                gun.SetLocalPositionAndRotation(Vector3.Lerp(from, to, t), Quaternion.Slerp(fromRotation, aim, t));
                if (gunModel != null) gunModel.localRotation = Quaternion.Slerp(modelFrom, Quaternion.identity, t);
                yield return null;
            }
            gun.SetLocalPositionAndRotation(to, aim);
            if (gunModel != null) gunModel.localRotation = Quaternion.identity;
        }

        private IEnumerator FireMotion(int shooter, int target, bool live, int healthAfter, Action onShot, Action onFinished)
        {
            if (gun == null)
            {
                onShot?.Invoke();
                onFinished?.Invoke();
                yield break;
            }
            float sign = shooter == 0 ? -1f : 1f;
            Vector3 held = gunHome + new Vector3(0, .39f, sign * .47f);
            Vector3 targetPoint = shooter == target
                ? seats[shooter].position - Vector3.up * .45f
                : players[target].position + Vector3.up * 1.1f;
            Quaternion aimRotation = Quaternion.LookRotation(targetPoint - held, Vector3.up);
            Vector3 start = gun.localPosition;
            Quaternion startRotation = gun.localRotation;
            Quaternion modelFrom = gunModel != null ? gunModel.localRotation : Quaternion.identity;
            if (cameraRig != null) cameraRig.Aim(shooter);
            for (float elapsed = 0; elapsed < .55f; elapsed += Time.deltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed / .55f);
                gun.SetLocalPositionAndRotation(Vector3.Lerp(start, held, t), Quaternion.Slerp(startRotation, aimRotation, t));
                if (gunModel != null) gunModel.localRotation = Quaternion.Slerp(modelFrom, Quaternion.identity, t);
                yield return null;
            }
            gun.SetLocalPositionAndRotation(held, aimRotation);
            if (gunModel != null) gunModel.localRotation = Quaternion.identity;
            // Breve vacilación: el temblor aumenta justo antes de apretar el gatillo.
            for (float elapsed = 0; elapsed < .68f; elapsed += Time.deltaTime)
            {
                float strength = Mathf.Lerp(.0015f, .0045f, elapsed / .68f);
                gun.localPosition = held + gun.right * (Mathf.Sin(elapsed * 23f) * strength)
                                         + Vector3.up * (Mathf.Sin(elapsed * 18f) * strength * .4f);
                gun.localRotation = aimRotation * Quaternion.Euler(
                    Mathf.Sin(elapsed * 17f) * .38f, Mathf.Sin(elapsed * 23f) * .32f, 0);
                yield return null;
            }
            gun.SetLocalPositionAndRotation(held, aimRotation);
            if (muzzleFlash != null) muzzleFlash.gameObject.SetActive(live);
            if (flashLight != null) flashLight.enabled = live;
            onShot?.Invoke();
            Vector3 recoiled = held - gun.forward * .17f + Vector3.up * .035f;
            Quaternion recoilRotation = aimRotation * Quaternion.Euler(-9f, 0, 0);
            gun.SetLocalPositionAndRotation(recoiled, recoilRotation);
            Coroutine hitReaction = null;
            if (live && shooter == target)
            {
                if (cameraRig != null) cameraRig.SelfImpact();
                if (selfHitOverlay != null) selfHitOverlay.Trigger();
            }
            else if (live && players != null && target < players.Length && players[target] != null)
            {
                var effect = players[target].GetComponent<PlayerHitEffect>();
                hitReaction = StartCoroutine(effect != null ? effect.Play(healthAfter > 0) : HitMotion(players[target]));
            }
            yield return new WaitForSeconds(.10f);
            if (muzzleFlash != null) muzzleFlash.gameObject.SetActive(false);
            if (flashLight != null) flashLight.enabled = false;
            if (live && shooter != target && cameraRig != null && players[target] != null)
                cameraRig.Focus(players[target].position + Vector3.up * .78f, 1.75f, .67f, .30f);
            for (float elapsed = 0; elapsed < .28f; elapsed += Time.deltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed / .28f);
                gun.SetLocalPositionAndRotation(Vector3.Lerp(recoiled, held, t),
                    Quaternion.Slerp(recoilRotation, aimRotation, t));
                yield return null;
            }
            gun.SetLocalPositionAndRotation(held, aimRotation);
            if (hitReaction != null) yield return hitReaction;
            if (live)
            {
                FocusHealth(target);
                yield return new WaitForSeconds(.85f);
            }
            if (cameraRig != null && seatIndex >= 0) cameraRig.SetSeat(seatIndex);
            yield return ManipulateMotion();
            onFinished?.Invoke();
        }

        private IEnumerator ManipulateMotion()
        {
            if (gun == null) yield break;
            Vector3 from = gun.localPosition;
            Quaternion fromRot = gun.localRotation;
            Quaternion modelFrom = gunModel != null ? gunModel.localRotation : Quaternion.identity;
            for (float t = 0; t < 1; t += Time.deltaTime * 4)
            {
                gun.localPosition = Vector3.Lerp(from, gunHome, t);
                gun.localRotation = Quaternion.Slerp(fromRot, gunRotation * Quaternion.Euler(0, 0, Mathf.Sin(t * 12) * 8), t);
                if (gunModel != null) gunModel.localRotation = Quaternion.Slerp(modelFrom, ModelRestRotation, t);
                yield return null;
            }
            gun.localPosition = gunHome; gun.localRotation = gunRotation;
            if (gunModel != null) gunModel.localRotation = ModelRestRotation;
        }

        private IEnumerator HitMotion(Transform figure)
        {
            Vector3 home = figure.localPosition;
            for (float t = 0; t < 1; t += Time.deltaTime * 5)
            {
                figure.localPosition = home + Vector3.back * (Mathf.Sin(t * Mathf.PI) * .16f);
                yield return null;
            }
            figure.localPosition = home;
        }
    }
}
