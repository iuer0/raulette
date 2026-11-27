#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Lacetania.Roulette
{
    public sealed class RaulArmReviewProbe : MonoBehaviour
    {
        public bool reviewGuille;
        private TableView view;
        private RaulAnimation Character => reviewGuille ? view.guille : view.raul;
        private string folder;
        private void Awake()
        {
            AudioListener.volume=0;
            Application.logMessageReceived+=(message,trace,type)=>{
                if(type==LogType.Exception || type==LogType.Error)
                {Debug.Log("[ArmsQA] FAILED "+message+" "+trace);UnityEditor.EditorApplication.Exit(1);}
            };
            view=FindFirstObjectByType<TableView>();
            FindFirstObjectByType<GameScreen>().enabled=false;
        }
        private void Save(string name)
        {
            var rt=new RenderTexture(960,720,24);
            view.tableCamera.targetTexture=rt;
            view.tableCamera.Render();view.tableCamera.Render();RenderTexture.active=rt;
            var png=new Texture2D(960,720,TextureFormat.RGB24,false);
            png.ReadPixels(new Rect(0,0,960,720),0,0);png.Apply();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),png.EncodeToPNG());
            RenderTexture.active=null;view.tableCamera.targetTexture=null;
            Destroy(png);Destroy(rt);
        }
        private static void Check(bool condition,string message)
        {
            if(!condition)throw new Exception("[ArmsQA] "+message);
        }
        private static float PointSegment(Vector3 point,Vector3 a,Vector3 b)
        {
            Vector3 axis=b-a;
            float t=axis.sqrMagnitude>.00001f ? Mathf.Clamp01(Vector3.Dot(point-a,axis)/axis.sqrMagnitude) : 0;
            return Vector3.Distance(point,a+axis*t);
        }
        private void CheckPose()
        {
            var r=Character;
            Vector3 outward=(r.rightUpperArm.position-r.leftUpperArm.position).normalized;
            Check(Vector3.Dot(r.rightForearm.position-r.rightUpperArm.position,outward)>-.025f,"Right elbow folded inward at "+r.frame);
            Check(Vector3.Dot(r.leftForearm.position-r.leftUpperArm.position,-outward)>-.025f,"Left elbow folded inward at "+r.frame);
            Check(r.leftHand.position.y>r.tableSurfaceHeight+.035f && r.rightHand.position.y>r.tableSurfaceHeight+.035f,
                "Wrist clipped into table at "+r.frame);
            Check(Vector3.Distance(r.rightHand.position,r.leftHand.position)>.16f,"Hands overlap at "+r.frame);
            for(int sample=0;sample<=10;sample++)
            {
                float t=sample/10f;
                Check(PointSegment(Vector3.Lerp(r.rightForearm.position,r.rightHand.position,t),r.leftForearm.position,r.leftHand.position)>.08f,
                    "Forearms intersect at "+r.frame);
            }
        }
        private IEnumerator Watch(IEnumerator motion)
        {
            var r=Character;
            Vector3 hand=r.rightHand.position;
            Quaternion wrist=r.rightHand.rotation,elbow=r.rightForearm.rotation;
            while(motion.MoveNext())
            {
                Check(Vector3.Distance(hand,r.rightHand.position)<.012f+5f*Time.deltaTime,"Wrist position snapped during target change/cancellation");
                Check(Quaternion.Angle(wrist,r.rightHand.rotation)<8f+900f*Time.deltaTime,"Wrist rotation snapped during target change/cancellation");
                Check(Quaternion.Angle(elbow,r.rightForearm.rotation)<12f+1100f*Time.deltaTime,"Elbow rotation snapped during target change/cancellation");
                CheckPose();
                hand=r.rightHand.position;wrist=r.rightHand.rotation;elbow=r.rightForearm.rotation;
                yield return motion.Current;
            }
        }

        private IEnumerator Start()
        {
            yield return null;
            folder=Path.GetFullPath(Path.Combine(Application.dataPath,reviewGuille ? "../../CapturasQA/Guille" : "../../CapturasQA/Brazos"));
            Directory.CreateDirectory(folder);
            view.StopAllCoroutines();view.cameraRig.StopAllCoroutines();
            view.SetSeat(reviewGuille ? 1 : 0);view.gun.gameObject.SetActive(false);
            if(view.firstPersonArms!=null)view.firstPersonArms.gameObject.SetActive(false);
            if(view.firstPersonRaulArms!=null)view.firstPersonRaulArms.gameObject.SetActive(false);
            var raul=Character;raul.gameObject.SetActive(true);raul.ShowGun(true);
            float maxGrip=0;
            for(int blend=0;blend<=4;blend++)for(int pose=1;pose<=104;pose++)
            {
                raul.take.SampleAnimation(raul.model.gameObject,(pose-1f)/30f);
                Vector3 grip=raul.animatedGun.InverseTransformPoint(raul.rightHand.position);
                Quaternion gripRotation=Quaternion.Inverse(raul.animatedGun.rotation)*raul.rightHand.rotation;
                raul.Sample(pose,true,blend/4f);
                CheckPose();
                float error=Vector3.Distance(raul.animatedGun.TransformPoint(grip),raul.rightHand.position);
                maxGrip=Mathf.Max(maxGrip,error);
                Check(error<.006f,"Grip detached at "+pose+" distance="+error);
                Check(Quaternion.Angle(gripRotation,Quaternion.Inverse(raul.animatedGun.rotation)*raul.rightHand.rotation)<.2f,"Grip rotation changed at "+pose);
            }
            Debug.Log("[ArmsQA] PASS 520 poses: elbows, hand/table clearance, forearm separation, grip position/rotation; max grip error="+maxGrip);
            raul.Sample(45);
            yield return Watch(raul.PreviewTarget(true,.4f));
            yield return Watch(raul.PreviewTarget(false,.4f));
            yield return Watch(raul.PreviewTarget(true,.4f));
            yield return Watch(raul.Move(104,.55f));
            Debug.Log("[ArmsQA] PASS smooth enemy/self transitions and cancellation without snaps");
            foreach(bool self in new[]{false,true})
                foreach(int frame in new[]{1,20,35,45,55,80,104})
                {
                    raul.Sample(frame,self);
                    yield return null;
                    foreach(int angle in new[]{0,1})
                    {
                        var at=angle==0 ? new Vector3(0,1.45f,-.20f) : new Vector3(-.82f,1.55f,.36f);
                        Vector3 look=new Vector3(0,1.08f,.82f);
                        if(reviewGuille) { at=Quaternion.Euler(0,180,0)*at;look=Quaternion.Euler(0,180,0)*look; }
                        view.tableCamera.transform.SetPositionAndRotation(at,
                            Quaternion.LookRotation(look-at));
                        Save((self?"Propio":"Rival")+"_"+frame+"_"+angle);
                    }
                    if(self && frame==55)
                    {
                        view.tableCamera.transform.position=new Vector3(-.78f,1.55f,.43f);
                        view.tableCamera.transform.LookAt(new Vector3(0,1.28f,1.08f));
                        if(reviewGuille)
                        {
                            view.tableCamera.transform.position=new Vector3(.78f,1.55f,-.43f);
                            view.tableCamera.transform.LookAt(new Vector3(0,1.28f,-1.08f));
                        }
                        Save("Disparo_propio_juego");
                    }
                    Debug.Log("[Arms] "+self+" frame="+frame+" shoulder="+raul.rightUpperArm.position+
                        " elbow="+raul.rightForearm.position+" hand="+raul.rightHand.position+" left="+raul.leftHand.position+
                        " gun="+raul.animatedGun.position);
                }
            int seat=reviewGuille ? 0 : 1;
            view.SetSeat(seat);view.cameraRig.SetSeat(seat,true);
            yield return null;
            Save("Primera_persona_J"+(seat+1));
            Debug.Log("[Arms] Capturas completadas: "+folder);
            UnityEditor.EditorApplication.Exit(0);
        }
    }
}
#endif
