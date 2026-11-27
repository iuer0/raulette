using System;
using System.Collections;
using UnityEngine;

namespace Lacetania.Roulette
{
    // Presentación de mesa y sincronización de los personajes con cada acción.
    [DefaultExecutionOrder(-1000)]
    public sealed class TableView : MonoBehaviour
    {
        public RaulAnimation raul;
        public RaulAnimation guille;
        public Transform gun;
        public Transform gunModel;
        public Transform[] players = new Transform[2];
        public Transform firstPersonArms;
        public Transform firstPersonRaulArms;
        public Transform muzzleFlash;
        public Light flashLight;
        public Transform[] bulletProps;
        public Material liveShellMaterial;
        public Material blankShellMaterial;
        public Camera tableCamera;
        public Transform[] seats = new Transform[2];
        public TableCameraRig cameraRig;
        public ItemAnimationPlayback itemPlayback;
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
        private Coroutine hitReaction;
        private Coroutine roomRecovery;
        private int seatIndex = -1;
        private bool showingLoadPreview;
        private bool presentingSeat;
        internal bool EntranceActive;
        private RoomLighting roomLighting;
        private Rigidbody droppedWeapon;
        private CapsuleCollider impactBody;
        private PhysicsMaterial gunPhysics;

        private void Awake()
        {
            if (TryGetComponent<CharacterSeatSetup>(out var selection)) selection.Apply(this);
            if (gun != null) { gunHome = gun.localPosition; gunRotation = gun.localRotation; }
            if (gunModel != null) gunModel.localRotation = ModelRestRotation;
            if (muzzleFlash != null) muzzleFlash.gameObject.SetActive(false);
            if (flashLight != null) flashLight.enabled = false;
            roomLighting = new RoomLighting();
        }

        public void Fire(int shooter, int target, bool live, int healthAfter, Action onShot, Action onFinished)
        {
            if (active != null) StopCoroutine(active);
            ClearDroppedWeapon();
            active = StartCoroutine(FireMotion(shooter, target, live, healthAfter, onShot, onFinished));
        }

        public void ResetFigures()
        {
            if(TryGetComponent<SmokingResidue>(out var residue))residue.Clear();
            if (itemPlayback != null) itemPlayback.Cancel();
            if (active != null) StopCoroutine(active);
            active = null;
            if (hitReaction != null) StopCoroutine(hitReaction);
            hitReaction = null;
            ClearDroppedWeapon();
            if (roomRecovery != null) StopCoroutine(roomRecovery);
            roomRecovery = Mathf.Approximately(roomLighting.Level, 1) ? null : StartCoroutine(RestoreRoom());
            if (cameraRig != null) cameraRig.ResetHit();
            foreach (var emitter in new[] { guille != null ? guille.flash : null, raul != null ? raul.flash : null, muzzleFlash })
                if (emitter != null) emitter.GetComponent<MuzzleParticles>().Clear();
            foreach (var figure in players)
                if (figure != null && figure.TryGetComponent<PlayerHitEffect>(out var effect)) effect.ResetPose();
            if (raul != null) raul.ResetPose();
            if (guille != null) guille.ResetPose();
        }

        private IEnumerator RestoreRoom()
        {
            float from = roomLighting.Level;
            const float seconds = .48f;
            for (float elapsed = 0; elapsed < seconds; elapsed += Time.deltaTime)
            {
                roomLighting.SetLevel(Mathf.Lerp(from, 1, Mathf.SmoothStep(0, 1, elapsed / seconds)));
                yield return null;
            }
            roomLighting.SetLevel(1);
            roomRecovery = null;
        }

        public void ShowDefeated(int player)
        {
            if (active != null) StopCoroutine(active);
            var actor = player == 0 ? guille : raul;
            actor.gameObject.SetActive(true);
            PresentSeat(false);
            HideLoadPreview();
            cameraRig.ShowDefeated(actor);
            if (actor.TryGetComponent<PlayerHitEffect>(out var hit) && hit.Collapsed) return;
            actor.ResetPose();
            active = StartCoroutine(actor.Slump());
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
            if (raul != null) { raul.ResetPose(); raul.GetComponent<Collider>().enabled = true; }
            if (guille != null) { guille.ResetPose(); guille.GetComponent<Collider>().enabled = true; }
            if (tableCamera == null || seats == null || player < 0 || player >= seats.Length || seats[player] == null) return;
            if (cameraRig != null && seatIndex != player) cameraRig.SetSeat(player, seatIndex < 0 || !Application.isPlaying);
            else if (cameraRig == null) tableCamera.transform.SetPositionAndRotation(seats[player].position, seats[player].rotation);
            seatIndex = player;
            if (players != null)
                for (int i = 0; i < players.Length; i++)
                    if (players[i] != null) players[i].gameObject.SetActive(i != player);
            PresentSeat(true);
        }

        private void PresentSeat(bool activeSeat)
        {
            presentingSeat = activeSeat;
            UpdateFirstPersonArms();
        }

        private void LateUpdate() => UpdateFirstPersonArms();

        private void UpdateFirstPersonArms()
        {
            // The cropped arm meshes belong to the seated POV only. Side shots,
            // travel between seats and reload close-ups can expose the mesh cuts.
            bool show = !EntranceActive && presentingSeat && seatIndex >= 0 && tableCamera != null && seats[seatIndex] != null &&
                (tableCamera.transform.position - seats[seatIndex].position).sqrMagnitude < .045f * .045f &&
                Quaternion.Angle(tableCamera.transform.rotation, seats[seatIndex].rotation) < 4f;
            SetArmVisibility(firstPersonArms, show && seatIndex == 0);
            SetArmVisibility(firstPersonRaulArms, show && seatIndex == 1);
        }

        private static void SetArmVisibility(Transform arms, bool visible)
        {
            if (arms != null && arms.gameObject.activeSelf != visible) arms.gameObject.SetActive(visible);
        }

        public void RefreshHealth(MatchState state)
        {
            for(int player=0;player<2;player++)
            {
                var actor=player==0?guille:raul;
                if(actor!=null)
                {
                    var cuffs=actor.GetComponent<HandcuffPose>()??actor.gameObject.AddComponent<HandcuffPose>();
                    cuffs.SetCuffed(state.skipNext[player] && !state.MatchOver && !state.awaitingNextRound);
                }
            }
            if (state == null || lifeTokens == null) return;
            for (int player = 0; player < 2; player++)
                for (int i = 0; i < 6; i++)
                {
                    int index = player * 6 + i;
                    if (index >= lifeTokens.Length || lifeTokens[index] == null) continue;
                    var token = lifeTokens[index];
                    bool on = i < state.players[player].health;
                    if (token.TryGetComponent<LifePilot>(out var pilot)) pilot.SetPowered(on);
                    else token.gameObject.SetActive(on);
                }
        }

        public void ResetLifeIndicators()
        {
            foreach (var token in lifeTokens)
                if (token != null && token.TryGetComponent<LifePilot>(out var pilot))
                    pilot.ResetPilot();
        }

        public void Aim(int shooter)
        {
            if (active != null) StopCoroutine(active);
            var actor = shooter == 0 ? guille : raul;
            if (actor != null)
            {
                active = StartCoroutine(CharacterAimMotion(shooter, actor));
                return;
            }
            if (cameraRig != null) cameraRig.Aim(shooter);
            active = StartCoroutine(AimMotion(shooter));
        }

        public void PreviewTarget(int shooter,int target)
        {
            if(active!=null)StopCoroutine(active);
            var actor = shooter == 0 ? guille : raul;
            if(actor!=null)
            {
                if(cameraRig!=null)cameraRig.CharacterAction(shooter,target==shooter);
                active=StartCoroutine(actor.PreviewTarget(target==shooter,.4f,holdSelfAim:true));
            }
            else active=StartCoroutine(PreviewGunTarget(shooter,target));
        }

        private IEnumerator PreviewGunTarget(int shooter,int target)
        {
            if(gun==null)yield break;
            Vector3 point=target==shooter ? seats[shooter].position-Vector3.up*.12f :
                players[target].position+Vector3.up*1.26f;
            Quaternion start=gun.rotation;
            Quaternion aim=Quaternion.LookRotation(point-gun.position,Vector3.up);
            for(float elapsed=0;elapsed<.4f;elapsed+=Time.deltaTime)
            {
                gun.rotation=Quaternion.Slerp(start,aim,Mathf.SmoothStep(0,1,elapsed/.4f));
                yield return null;
            }
            gun.rotation=aim;
        }

        public IEnumerator PresentItemUse(GameObject model, ItemKind kind, int player, Action onEffect = null)
        {
            if (itemPlayback != null && itemPlayback.Supports(kind))
            {
                var actor = player == 0 ? guille : raul;
                PresentSeat(false);
                if (cameraRig != null) cameraRig.ItemAction(actor);
                yield return itemPlayback.Play(kind, actor, model, onEffect,
                    () => { if (cameraRig != null) cameraRig.SetSeat(player); });
                yield break;
            }
            if(model==null){yield return new WaitForSeconds(.65f);yield break;}
            Transform visual=model.transform;
            Vector3 position=visual.localPosition;
            Quaternion rotation=visual.localRotation;
            for(float elapsed=0;elapsed<.65f;elapsed+=Time.deltaTime)
            {
                if(visual==null)yield break;
                float lift=Mathf.Sin(Mathf.PI*elapsed/.65f);
                visual.localPosition=position+Vector3.up*(.035f*lift);
                visual.localRotation=rotation*Quaternion.Euler(0,12f*lift,7f*lift);
                yield return null;
            }
            if(visual!=null)visual.SetLocalPositionAndRotation(position,rotation);
        }

        public void ReturnOverview()
        {
            if (active != null) StopCoroutine(active);
            if (cameraRig != null && seatIndex >= 0) cameraRig.SetSeat(seatIndex);
            active = StartCoroutine(ManipulateMotion());
        }

        public void FocusItem(Vector3 point)
        {
            if (cameraRig != null) cameraRig.Focus(point+Vector3.up*.04f,.40f,.23f,.38f);
        }

        public void FocusHealth(int player)
        {
            if (cameraRig != null && lifeBars != null && player >= 0 && player < lifeBars.Length && lifeBars[player] != null)
                cameraRig.FocusHealth(lifeBars[player].position + Vector3.up * .07f);
        }

        public void PresentReload()
        {
            if (cameraRig != null && gun != null)
            {
                Vector3 center = gun.parent != null ? gun.parent.TransformPoint(gunHome) : gunHome;
                cameraRig.Focus(center + Vector3.up * .04f, .50f, .38f, .42f);
            }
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
                    float displaySize = kind == ItemKind.Porro ? .095f : .115f;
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


        private IEnumerator CharacterAimMotion(int shooter, RaulAnimation actor)
        {
            players[shooter].gameObject.SetActive(true);
            players[shooter].GetComponent<Collider>().enabled = false;
            PresentSeat(false);
            if (cameraRig != null) cameraRig.CharacterAction(shooter, false);
            actor.Sample(1);
            // Bring the tabletop gun into the supplied pickup position before
            // switching to the gun baked with the hands in Blender.
            Vector3 from = gun.position;
            Vector3 pickup = actor.animatedGun.position;
            for (float t = 0; t < .24f; t += Time.deltaTime)
            {
                gun.position = Vector3.Lerp(from, pickup, Mathf.SmoothStep(0, 1, t / .24f));
                yield return null;
            }
            gun.gameObject.SetActive(false);
            actor.ShowGun(true);
            yield return actor.Move(RaulAnimation.AimFrame, 44f / 30f);
        }

        private IEnumerator CharacterFireMotion(int shooter, RaulAnimation actor, int target, bool live, int healthAfter, Action onShot, Action onFinished)
        {
            players[shooter].gameObject.SetActive(true);
            PresentSeat(false);
            gun.gameObject.SetActive(false);
            actor.ShowGun(true);
            if (cameraRig != null) cameraRig.CharacterAction(shooter, target == shooter);
            bool self = target == shooter;
            // Also handles a target click made during the pickup animation.
            if (actor.frame < RaulAnimation.AimFrame)
                yield return actor.Move(RaulAnimation.AimFrame, (RaulAnimation.AimFrame - actor.frame) / 30f, self);
            yield return actor.Move(RaulAnimation.ShotFrame, 10f / 30f, self);
            onShot?.Invoke();
            actor.flash.GetComponent<MuzzleParticles>().Fire(live, self);
            bool dropped = live && self;
            bool survives = healthAfter > 0;
            if (live)
            {
                var victim = target == 0 ? guille : raul;
                Vector3 right = (victim.rightUpperArm.position - victim.leftUpperArm.position).normalized;
                if (dropped)
                {
                    if (selfHitOverlay != null) selfHitOverlay.Trigger();
                    ReleaseWeapon(actor, right);
                }
                if (cameraRig != null) cameraRig.FocusHit(victim, self ? right : -right, self);
                if (victim.TryGetComponent<PlayerHitEffect>(out var effect))
                    hitReaction = StartCoroutine(effect.Play(survives, roomLighting,
                        dropped ? actor.PrepareRelaxedPose() : null, cameraRig != null ? cameraRig.RecoverFromHit : null));
            }
            if (!dropped)
            {
                yield return actor.Move(104, 49f / 30f, self);
                actor.ResetPose();
            }
            if (hitReaction != null) yield return hitReaction;
            hitReaction = null;

            if (!live || survives)
            {
                if (!live && cameraRig != null && seatIndex >= 0) cameraRig.SetSeat(seatIndex);
                yield return ManipulateMotion();
            }
            onFinished?.Invoke();
        }

        private void ReleaseWeapon(RaulAnimation actor, Vector3 outward)
        {
            Transform held = actor.animatedGun;
            var mesh = held.GetComponent<MeshFilter>().sharedMesh;
            Vector3 scale = held.lossyScale;
            var loose = new GameObject("Pistola_soltada");
            loose.transform.SetPositionAndRotation(held.TransformPoint(mesh.bounds.center), held.rotation);
            var visual = new GameObject("Modelo_pistola");
            visual.transform.SetParent(loose.transform);
            visual.transform.SetPositionAndRotation(held.position, held.rotation);
            visual.transform.localScale = scale;
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;
            visual.AddComponent<MeshRenderer>().sharedMaterials = held.GetComponent<MeshRenderer>().sharedMaterials;
            var shape = loose.AddComponent<BoxCollider>();
            shape.size = Vector3.Scale(mesh.bounds.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            if (gunPhysics == null) gunPhysics = new PhysicsMaterial("Pistola_acero") { dynamicFriction = .42f, staticFriction = .52f, bounciness = .24f };
            shape.sharedMaterial = gunPhysics;
            impactBody = actor.gameObject.AddComponent<CapsuleCollider>();
            impactBody.center = new Vector3(0, 1.13f, 0);
            impactBody.radius = .135f;
            impactBody.height = .57f;
            actor.ShowGun(false);
            droppedWeapon = loose.AddComponent<Rigidbody>();
            droppedWeapon.mass = .84f;
            droppedWeapon.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            droppedWeapon.interpolation = RigidbodyInterpolation.Interpolate;
            Vector3 towardAisle = Vector3.ProjectOnPlane(outward, Vector3.up).normalized;
            droppedWeapon.linearVelocity = towardAisle * 2.45f - actor.model.forward * .24f + Vector3.up * .42f;
            droppedWeapon.angularVelocity = actor.model.forward * 5.6f + Vector3.up * 2.1f;
        }

        private void ClearDroppedWeapon()
        {
            if (droppedWeapon != null)
            {
                droppedWeapon.gameObject.SetActive(false);
                Destroy(droppedWeapon.gameObject);
                droppedWeapon = null;
            }
            if (impactBody != null)
            {
                impactBody.enabled = false;
                Destroy(impactBody);
                impactBody = null;
            }
        }

        private IEnumerator AimMotion(int shooter)
        {
            if (gun == null) yield break;
            Vector3 from = gun.localPosition;
            Quaternion fromRotation = gun.localRotation;
            Quaternion modelFrom = gunModel != null ? gunModel.localRotation : Quaternion.identity;
            float sign = shooter == 0 ? -1f : 1f;
            Vector3 to = gunHome + new Vector3(0,.16f, sign * .18f);
            Vector3 enemy = players[1 - shooter].position + Vector3.up*1.26f;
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
            var actor = shooter == 0 ? guille : raul;
            if (actor != null)
            {
                yield return CharacterFireMotion(shooter, actor, target, live, healthAfter, onShot, onFinished);
                yield break;
            }
            if (gun == null)
            {
                onShot?.Invoke();
                onFinished?.Invoke();
                yield break;
            }
            float sign = shooter == 0 ? -1f : 1f;
            Vector3 held = gunHome + new Vector3(0,.20f,sign*.24f);
            Vector3 targetPoint = shooter == target
                ? seats[shooter].position - Vector3.up*.12f
                : players[target].position + Vector3.up*1.26f;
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
            if (muzzleFlash != null) muzzleFlash.GetComponent<MuzzleParticles>().Fire(live);
            onShot?.Invoke();
            Vector3 recoiled = held - gun.forward*.065f + Vector3.up * .035f;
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
                hitReaction = StartCoroutine(effect != null ? effect.Play(healthAfter > 0, roomLighting) : HitMotion(players[target]));
            }
            yield return new WaitForSeconds(.10f);
            if (live && shooter != target && cameraRig != null && players[target] != null)
                cameraRig.Focus(players[target].position + Vector3.up*1.10f,.80f,.30f,.30f);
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
            var actor = seatIndex == 0 ? guille : raul;
            if (actor != null && actor.frame > 1.01f)
            {
                yield return actor.Move(104, .55f);
                actor.ResetPose();
            }
            ClearDroppedWeapon();
            if (gun != null) gun.gameObject.SetActive(true);
            PresentSeat(true);
            if (raul != null) raul.GetComponent<Collider>().enabled = true;
            if (guille != null) guille.GetComponent<Collider>().enabled = true;
            if (players != null && seatIndex >= 0 && players[seatIndex] != null) players[seatIndex].gameObject.SetActive(false);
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

        private void OnDestroy()
        {
            ClearDroppedWeapon();
            if (gunPhysics != null) Destroy(gunPhysics);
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
