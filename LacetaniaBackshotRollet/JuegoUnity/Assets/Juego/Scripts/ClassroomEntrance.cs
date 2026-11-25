using System.Collections;
using UnityEngine;

namespace Lacetania.Roulette
{
    // First-person walk, chair glance, turn and sit, following the supplied reference.
    public sealed class ClassroomEntrance : MonoBehaviour
    {
        private static bool requested;
        public bool Running { get; private set; }
        public float Progress { get; private set; }
        public const float Duration = 12.8f;
        private Transform chair;
        private Vector3 chairHome;
        private float fade;
        private Transform waitingActor,waitingChair;
        private Quaternion actorFacing,chairFacing;
        private bool turning;
        private float turnAt;
        internal bool Turned {get;private set;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() => requested=false;
        public static void Request() => requested=true;
        public static bool Consume() { bool value=requested; requested=false; return value; }

        public IEnumerator Play(TableView view)
        {
            Running=true; fade=1;
            view.EntranceActive=true;
            view.cameraRig.SetSeat(0,true);
            view.guille.gameObject.SetActive(false);
            view.raul.gameObject.SetActive(true);
            view.raul.ResetPose();
            waitingActor=view.raul.transform;
            waitingChair=GameObject.Find("Silla_Jugador2")?.transform;
            actorFacing=waitingActor.rotation;
            chairFacing=waitingChair!=null?waitingChair.rotation:Quaternion.identity;
            waitingActor.rotation=Quaternion.AngleAxis(180,Vector3.up)*actorFacing;
            if(waitingChair!=null)waitingChair.rotation=Quaternion.AngleAxis(180,Vector3.up)*chairFacing;
            turning=false;Turned=false;
            var eye=view.tableCamera.transform;
            var seat=view.seats[0];
            chair=GameObject.Find("Silla_Jugador1")?.transform;
            if(chair!=null)chairHome=chair.position;
            Vector3 destination=seat.position;
            Vector3 start=destination+new Vector3(.48f,0,-6.6f);start.y=1.67f;
            Vector3 approach=destination+new Vector3(.24f,0,-1.1f);approach.y=1.66f;
            Vector3 beside=destination+new Vector3(.49f,0,-.35f);beside.y=1.64f;
            Quaternion startLook=Quaternion.LookRotation(new Vector3(-.04f,-.035f,1));
            Quaternion chairLook=Quaternion.LookRotation((destination+Vector3.down*.75f)-beside);
            Quaternion tableLook=Quaternion.LookRotation(view.raul.head.position-beside);
            for(float elapsed=0;elapsed<Duration;elapsed+=Mathf.Min(Time.unscaledDeltaTime,.05f))
            {
                Progress=elapsed/Duration;
                fade=1-Mathf.SmoothStep(0,1,elapsed/.8f);
                Vector3 position; Quaternion rotation;
                float walking;
                if(elapsed<6.2f)
                {
                    float t=Smooth(elapsed/6.2f);
                    position=Vector3.Lerp(start,approach,t);
                    rotation=Quaternion.Slerp(startLook,Quaternion.LookRotation(view.raul.head.position-approach),t);
                    walking=Mathf.Sin(t*Mathf.PI);
                }
                else if(elapsed<8.3f)
                {
                    float t=Smooth((elapsed-6.2f)/2.1f);
                    position=Vector3.Lerp(approach,beside,t);
                    rotation=Quaternion.Slerp(Quaternion.LookRotation(view.raul.head.position-approach),chairLook,t);
                    walking=(1-t)*.35f;
                    if(chair!=null)chair.position=chairHome+Vector3.back*(t*.23f);
                }
                else if(elapsed<10.1f)
                {
                    float t=Smooth((elapsed-8.3f)/1.8f);
                    position=Vector3.Lerp(beside,new Vector3(destination.x,1.61f,destination.z),t);
                    rotation=Quaternion.Slerp(chairLook,tableLook,t);
                    walking=0;
                }
                else
                {
                    float t=Smooth((elapsed-10.1f)/2.7f);
                    position=Vector3.Lerp(new Vector3(destination.x,1.61f,destination.z),destination,t);
                    rotation=Quaternion.Slerp(tableLook,seat.rotation,t);
                    walking=0;
                    if(chair!=null)chair.position=Vector3.Lerp(chairHome+Vector3.back*.23f,chairHome,t);
                }
                position+=Vector3.up*(Mathf.Sin(elapsed*8.4f)*.009f*walking)+Vector3.right*(Mathf.Sin(elapsed*4.2f)*.006f*walking);
                Vector3 distance=position-waitingActor.position;distance.y=0;
                if(!turning && distance.sqrMagnitude<3.75f*3.75f){turning=true;turnAt=elapsed;}
                if(turning)
                {
                    float turn=Smooth((elapsed-turnAt)/1.85f);
                    waitingActor.rotation=Quaternion.Slerp(Quaternion.AngleAxis(180,Vector3.up)*actorFacing,actorFacing,turn);
                    if(waitingChair!=null)waitingChair.rotation=Quaternion.Slerp(Quaternion.AngleAxis(180,Vector3.up)*chairFacing,chairFacing,turn);
                    Turned=turn>=1;
                }
                eye.SetPositionAndRotation(position,rotation);
                yield return null;
            }
            Finish(view);
        }
        private static float Smooth(float t) { t=Mathf.Clamp01(t);return t*t*t*(t*(t*6-15)+10); }
        private void Finish(TableView view)
        {
            if(chair!=null)chair.position=chairHome;
            RestoreWaiting();
            view.EntranceActive=false;
            view.cameraRig.SetSeat(0,true);view.SetSeat(0);
            Progress=1;fade=0;Running=false;
        }
        private void RestoreWaiting()
        {
            if(waitingActor!=null)waitingActor.rotation=actorFacing;
            if(waitingChair!=null)waitingChair.rotation=chairFacing;
        }
        private void OnDisable() { if(chair!=null)chair.position=chairHome;RestoreWaiting(); }
        public void Draw()
        {
            if(!Running || fade<=0)return;
            var previous=GUI.color;GUI.color=new Color(0,0,0,fade);
            GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture);GUI.color=previous;
        }
    }
}
