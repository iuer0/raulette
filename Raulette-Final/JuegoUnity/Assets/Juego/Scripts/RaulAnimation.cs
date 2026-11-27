using System.Collections;
using UnityEngine;

namespace Lacetania.Roulette
{
    // The supplied 104-frame take is sampled explicitly so target selection can
    // hold the aim pose without firing, and frame 55 remains the single shot cue.
    public sealed class RaulAnimation : MonoBehaviour
    {
        public Transform model;
        public AnimationClip take;
        public Transform animatedGun;
        public Transform rightUpperArm;
        public Transform head;
        public Transform rightForearm;
        public Transform rightHand;
        public Transform leftUpperArm, leftForearm, leftHand;
        public Transform[] thighs, shins, feet;
        public float tableLift = .085f;
        public float tableSurfaceHeight = .902f;
        public Transform muzzle;
        public Transform muzzleAim;
        public Transform opponent;
        public Transform flash;
        public Light flashLight;
        public float frame = 1f;
        public const float AimFrame = 45f, ShotFrame = 55f, LastFrame = 104f;


        private float targetBlend;
        private Renderer gunRenderer;

        private void Awake() { Sample(1); ShowGun(false); SetFlash(false); }

        public void Sample(float value, bool atSelf = false, float selfWeight = 1f)
        {
            frame = Mathf.Clamp(value, 1, LastFrame);

            if (take == null || model == null) return;
            take.SampleAnimation(model.gameObject, (frame - 1f) / 30f);
            targetBlend=atSelf ? Mathf.Clamp01(selfWeight) : 0;
            if(gunRenderer==null && animatedGun!=null)gunRenderer=animatedGun.GetComponent<Renderer>();
            // Preserve the original grip while adapting the take to this table.
            // Both wrists must clear its surface, including the lower left hand.
            float onTable=1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(14,26,frame))+
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(85,103,frame));
            float lift=tableLift;
            if(gunRenderer!=null)
                lift+=Mathf.Max(0,tableSurfaceHeight+.004f-gunRenderer.bounds.min.y-tableLift)*onTable;
            if(rightHand!=null && rightForearm!=null)
            {
                Quaternion rotation=rightHand.rotation;
                Vector3 target=rightHand.position+model.up*lift;
                target.y=Mathf.Max(target.y,tableSurfaceHeight+.046f);
                Vector3 gripOffset=animatedGun!=null ? rightHand.position-animatedGun.position : Vector3.zero;
                SolveArm(target);
                rightHand.rotation=rotation;
                if(animatedGun!=null)animatedGun.position=rightHand.position-gripOffset;
            }
            if(leftHand!=null && leftForearm!=null)
            {
                Quaternion rotation=leftHand.rotation;
                Vector3 target=leftHand.position+model.up*tableLift;
                target.y=Mathf.Max(target.y,tableSurfaceHeight+.046f);
                SolveLimb(leftUpperArm,leftForearm,leftHand,target,ArmBendHint(leftUpperArm,leftForearm,rightUpperArm));
                leftHand.rotation=rotation;
            }
            if (feet != null && thighs != null && shins != null)
                for(int leg=0;leg<feet.Length;leg++)
                {
                    Vector3 target=feet[leg].position;target.y=.081f;
                    Quaternion rotation=feet[leg].rotation;
                    SolveLimb(thighs[leg],shins[leg],feet[leg],target,model.forward+Vector3.up*.1f);
                    feet[leg].rotation=rotation;
                }
            if(frame>25 && rightUpperArm!=null && head!=null && animatedGun!=null && muzzle!=null && muzzleAim!=null)
            {
                float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(25,43,frame))*
                    (1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(72,100,frame)));
                Vector3 gunPosition=animatedGun.position;
                Quaternion gunRotation=animatedGun.rotation;
                Vector3 handPosition=rightHand.position;
                Quaternion handRotation=rightHand.rotation;
                Vector3 barrel=muzzleAim.position-muzzle.position;
                // Build both target poses from the same unmodified grip. Blend
                // between them before solving the arm, including on cancellation.
                Quaternion enemyTurn=opponent!=null ? Quaternion.FromToRotation(barrel,
                    opponent.position+Vector3.up*1.26f-muzzle.position) : Quaternion.identity;
                Vector3 enemyPosition=rightUpperArm.position+enemyTurn*(gunPosition-rightUpperArm.position);
                Quaternion enemyRotation=enemyTurn*gunRotation;
                Vector3 outward=(rightUpperArm.position-leftUpperArm.position).normalized;
                // Keep the self-shot in front of the chin. The old temple pose
                // required an extreme wrist fold even with a valid elbow.
                Vector3 selfDirection=(model.up*.85f-model.forward*.45f).normalized;
                Quaternion selfTurn=Quaternion.FromToRotation(barrel,selfDirection);
                Vector3 selfMuzzle=head.position+model.forward*.16f+model.up*.015f+outward*.03f;
                Vector3 selfPosition=selfMuzzle-selfTurn*(muzzle.position-gunPosition);
                Quaternion selfRotation=selfTurn*gunRotation;
                Vector3 desiredPosition=Vector3.Lerp(enemyPosition,selfPosition,targetBlend);
                Quaternion desiredRotation=Quaternion.Slerp(enemyRotation,selfRotation,targetBlend);
                Quaternion turn=Quaternion.Slerp(Quaternion.identity,desiredRotation*Quaternion.Inverse(gunRotation),weight);
                Vector3 held=Vector3.Lerp(gunPosition,desiredPosition,weight);
                SolveArm(held+turn*(handPosition-gunPosition));
                rightHand.rotation=turn*handRotation;
                // Anchor the weapon to the solved wrist, not the ideal IK
                // target: Rigify scale compensation can leave a small residual.
                animatedGun.SetPositionAndRotation(rightHand.position-turn*(handPosition-gunPosition),turn*gunRotation);
            }
            if (flash != null && muzzle != null && muzzleAim != null)
                flash.SetPositionAndRotation(muzzle.position, Quaternion.LookRotation(muzzleAim.position - muzzle.position));
        }

        internal void OffsetItemHand(bool left, Vector3 offset)
        {
            var upper = left ? leftUpperArm : rightUpperArm;
            var forearm = left ? leftForearm : rightForearm;
            var hand = left ? leftHand : rightHand;
            if (upper == null || forearm == null || hand == null || offset.sqrMagnitude < 1e-10f) return;
            Quaternion rotation = hand.rotation;
            SolveLimb(upper, forearm, hand, hand.position + offset,
                ArmBendHint(upper, forearm, left ? rightUpperArm : leftUpperArm));
            hand.rotation = rotation;
        }

        private void SolveArm(Vector3 target)
        {
            SolveLimb(rightUpperArm,rightForearm,rightHand,target,ArmBendHint(rightUpperArm,rightForearm,leftUpperArm));
        }

        private Vector3 ArmBendHint(Transform upper,Transform forearm,Transform opposite)
        {
            // Derive the anatomical side from the shoulders: the FBX's local X
            // is reversed by its import rotation. A fixed +/-model.right pole
            // was folding both elbows inward and crossing the forearms.
            Vector3 outward=opposite!=null ? (upper.position-opposite.position).normalized :
                Vector3.ProjectOnPlane(upper.position-head.position,model.up).normalized;
            return forearm.position-upper.position+outward*.20f-model.up*.05f;
        }

        public void PoseCuffed(float weight)
        {
            Sample(1);
            Vector3 shoulders=(leftUpperArm.position+rightUpperArm.position)*.5f;
            Vector3 side=(rightUpperArm.position-leftUpperArm.position).normalized;
            Vector3 center=shoulders+model.forward*.27f;
            center.y=tableSurfaceHeight+.09f;
            Vector3 left=Vector3.Lerp(leftHand.position,center-side*.10f,weight);
            Vector3 right=Vector3.Lerp(rightHand.position,center+side*.10f,weight);
            Quaternion leftRest=leftHand.rotation,rightRest=rightHand.rotation;
            SolveLimb(leftUpperArm,leftForearm,leftHand,left,ArmBendHint(leftUpperArm,leftForearm,rightUpperArm));
            SolveLimb(rightUpperArm,rightForearm,rightHand,right,ArmBendHint(rightUpperArm,rightForearm,leftUpperArm));
            leftHand.rotation=Quaternion.Slerp(leftHand.rotation,leftRest,weight);
            rightHand.rotation=Quaternion.Slerp(rightHand.rotation,rightRest,weight);
        }

        private static void SolveLimb(Transform upperBone,Transform lowerBone,Transform end,Vector3 target,Vector3 bendHint)
        {
            // Rigify exports animated scales on its split deform bones. Refine
            // the solve with the measured lengths so those scales do not leave
            // the wrist detached from the grip after rotating the elbow.
            for(int iteration=0;iteration<3;iteration++)
            {
                Vector3 shoulder=upperBone.position;
                float upper=Vector3.Distance(shoulder,lowerBone.position);
                float lower=Vector3.Distance(lowerBone.position,end.position);
                if(upper<.0001f || lower<.0001f)return;
                Vector3 delta=target-shoulder;
                float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(upper-lower)+.001f,upper+lower-.001f);
                Vector3 direction=delta.normalized;
                float along=(upper*upper-lower*lower+distance*distance)/(2*distance);
                float perpendicular=Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
                Vector3 bend=Vector3.ProjectOnPlane(bendHint,direction).normalized;
                if(bend.sqrMagnitude<.001f)bend=Vector3.Cross(direction,upperBone.right).normalized;
                Vector3 elbow=shoulder+direction*along+bend*perpendicular;
                Vector3 beforeUpper=lowerBone.position-shoulder;
                Vector3 beforeLower=end.position-lowerBone.position;
                Vector3 beforePlane=Vector3.Cross(beforeUpper,beforeLower);
                Vector3 afterUpper=elbow-shoulder;
                Vector3 afterPlane=Vector3.Cross(afterUpper,target-elbow);
                Quaternion swing=Quaternion.FromToRotation(beforeUpper,afterUpper);
                if(beforePlane.sqrMagnitude>.000001f && afterPlane.sqrMagnitude>.000001f)
                {
                    // Match the complete hinge frame, not only the upper-arm
                    // direction, so the forearm cannot acquire a random roll.
                    swing=Quaternion.LookRotation(afterUpper,afterPlane)*
                        Quaternion.Inverse(Quaternion.LookRotation(beforeUpper,beforePlane));
                }
                upperBone.rotation=swing*upperBone.rotation;
                lowerBone.rotation=Quaternion.FromToRotation(end.position-lowerBone.position,target-lowerBone.position)*lowerBone.rotation;
                if((end.position-target).sqrMagnitude<.00000025f)break;
            }
        }

        public IEnumerator PreviewTarget(bool self,float seconds,bool holdSelfAim = false)
        {
            float from=targetBlend;
            for(float elapsed=0;elapsed<seconds;elapsed+=Time.deltaTime)
            {
                float blend=Mathf.Lerp(from,self ? 1f : 0f,Mathf.SmoothStep(0,1,elapsed/seconds));
                Sample(AimFrame,true,blend);
                yield return null;
            }
            Sample(AimFrame,self);
            if (!holdSelfAim || !self || rightHand == null || animatedGun == null) yield break;

            // Rotate both around the wrist so the grip stays attached.
            Quaternion handRest = rightHand.rotation;
            Quaternion gunRest = animatedGun.rotation;
            Vector3 gripOffset = animatedGun.position - rightHand.position;
            for (float elapsed = 0; ; elapsed += Time.deltaTime)
            {
                float strength = Mathf.SmoothStep(0, 1, elapsed / .20f);
                float pitch = (Mathf.PerlinNoise(elapsed * 9f, 3.2f) - .5f) * 2.4f;
                float yaw = (Mathf.PerlinNoise(elapsed * 11f, 8.7f) - .5f) * 2.8f;
                Quaternion tremor = Quaternion.AngleAxis(pitch * strength, model.right) *
                    Quaternion.AngleAxis(yaw * strength, model.up);
                rightHand.rotation = tremor * handRest;
                animatedGun.SetPositionAndRotation(rightHand.position + tremor * gripOffset, tremor * gunRest);
                yield return null;
            }
        }

        public IEnumerator Move(float to, float seconds, bool atSelf = false)
        {
            float start = frame;
            float fromBlend=targetBlend;
            for (float elapsed = 0; elapsed < seconds; elapsed += Time.deltaTime)
            {
                float t=Mathf.Clamp01(elapsed/seconds);
                Sample(Mathf.Lerp(start,to,t),true,Mathf.Lerp(fromBlend,atSelf ? 1f:0f,Mathf.SmoothStep(0,1,t)));
                yield return null;
            }
            Sample(to, atSelf);
        }

        public void ShowGun(bool show) { if (animatedGun != null) animatedGun.gameObject.SetActive(show); }
        public void SetFlash(bool show)
        {
            if (flash != null) flash.gameObject.SetActive(show);
            if (flashLight != null) flashLight.enabled = show;
        }
        public System.Action<float> PrepareRelaxedPose()
        {
            var bones = model.GetComponentsInChildren<Transform>(true);
            var before = new LocalPose[bones.Length];
            var after = new LocalPose[bones.Length];
            for (int i = 0; i < bones.Length; i++) before[i] = new LocalPose(bones[i]);
            Vector3 flashPosition = flash.position;
            Quaternion flashRotation = flash.rotation;
            Sample(1);
            flash.SetPositionAndRotation(flashPosition, flashRotation);
            for (int i = 0; i < bones.Length; i++)
            {
                after[i] = new LocalPose(bones[i]);
                before[i].Apply(bones[i]);
            }
            return weight =>
            {
                for (int i = 0; i < bones.Length; i++)
                {
                    bones[i].SetLocalPositionAndRotation(Vector3.Lerp(before[i].Position, after[i].Position, weight),
                        Quaternion.Slerp(before[i].Rotation, after[i].Rotation, weight));
                    bones[i].localScale = Vector3.Lerp(before[i].Scale, after[i].Scale, weight);
                }
            };
        }

        private readonly struct LocalPose
        {
            public readonly Vector3 Position, Scale;
            public readonly Quaternion Rotation;

            public LocalPose(Transform bone)
            {
                Position = bone.localPosition;
                Rotation = bone.localRotation;
                Scale = bone.localScale;
            }

            public void Apply(Transform bone)
            {
                bone.SetLocalPositionAndRotation(Position, Rotation);
                bone.localScale = Scale;
            }
        }

        public System.Action<float> PrepareLimpPose()
        {
            Transform neck = head.parent;
            // Rigify exports the facial deform bones on a separate branch.
            // Apply the same world-space turn to both branches about the neck.
            Transform face = System.Array.Find(model.GetComponentsInChildren<Transform>(),
                bone => bone.name == "ORG-spine.006" && !bone.IsChildOf(neck));
            var neckStart = new LocalPose(neck);
            var faceStart = face != null ? new LocalPose(face) : default;
            return weight =>
            {
                neckStart.Apply(neck);
                if (face != null) faceStart.Apply(face);
                Vector3 pivot = neck.position;
                Quaternion turn = Quaternion.AngleAxis(12f * weight, model.forward) * Quaternion.AngleAxis(54f * weight, model.right);
                neck.rotation = turn * neck.rotation;
                if (face != null)
                    face.SetPositionAndRotation(pivot + turn * (face.position - pivot), turn * face.rotation);
            };
        }

        public IEnumerator Slump()
        {
            var pose = PrepareLimpPose();
            const float seconds = .85f;
            for (float elapsed = 0; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                pose(Mathf.SmoothStep(0, 1, elapsed / seconds));
                yield return null;
            }
            pose(1);
        }

        public void ResetPose() { targetBlend=0; Sample(1); ShowGun(false); SetFlash(false); }
    }
}
