using UnityEngine;
namespace Lacetania.Roulette
{
    [DefaultExecutionOrder(900)]
    public sealed class HandcuffPose:MonoBehaviour
    {
        private RaulAnimation actor;
        private PlayerHitEffect hit;
        private Transform visual,left,right;
        private Transform[] links;
        private bool cuffed;
        private float weight;
        private static Mesh ringMesh;
        internal bool Cuffed=>cuffed;
        internal bool Visible=>visual!=null && visual.gameObject.activeSelf;
        private void Awake(){actor=GetComponent<RaulAnimation>();hit=GetComponent<PlayerHitEffect>();}
        public void SetCuffed(bool value)=>cuffed=value;
        private void LateUpdate()
        {
            if(actor==null || actor.head==null)return;
            float old=weight;
            weight=Mathf.MoveTowards(weight,cuffed?1:0,Time.deltaTime/.65f);
            if(weight<=0 && old<=0){if(visual!=null)visual.gameObject.SetActive(false);return;}
            // Never replace the gun, hit, revival or item pose with the idle restraint pose.
            if(actor.frame<=1.01f && (hit==null || !hit.Collapsed))actor.PoseCuffed(weight);
            if(visual==null)Create();
            visual.gameObject.SetActive(weight>0);
            Vector3 l=actor.leftHand.position+(actor.leftForearm.position-actor.leftHand.position).normalized*.026f;
            Vector3 r=actor.rightHand.position+(actor.rightForearm.position-actor.rightHand.position).normalized*.026f;
            left.SetPositionAndRotation(l,Quaternion.LookRotation(actor.leftHand.position-actor.leftForearm.position));
            right.SetPositionAndRotation(r,Quaternion.LookRotation(actor.rightHand.position-actor.rightForearm.position));
            left.localScale=right.localScale=Vector3.one*Mathf.SmoothStep(0,1,weight);
            for(int i=0;i<links.Length;i++)
            {
                float t=(i+1f)/(links.Length+1);
                links[i].position=Vector3.Lerp(l,r,t)-Vector3.up*(Mathf.Sin(t*Mathf.PI)*.035f);
                links[i].rotation=Quaternion.LookRotation((r-l).normalized,actor.model.forward)*Quaternion.Euler(i%2==0?90:0,0,0);
                links[i].localScale=Vector3.one*(.28f*weight);
            }
        }
        private void Create()
        {
            if(ringMesh==null)ringMesh=Ring();
            visual=new GameObject("Esposas_En_Munecas").transform;visual.SetParent(transform,false);
            var material=Resources.Load<Material>("CuffMetal");
            Transform Make(string name)
            {
                var go=new GameObject(name);go.transform.SetParent(visual,false);
                go.AddComponent<MeshFilter>().sharedMesh=ringMesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
                return go.transform;
            }
            left=Make("Esposa_izquierda");right=Make("Esposa_derecha");
            links=new Transform[5];for(int i=0;i<links.Length;i++)links[i]=Make("Eslabon_"+i);
        }
        private static Mesh Ring()
        {
            const int around=16,tube=5;
            var vertices=new Vector3[around*tube];var triangles=new int[around*tube*6];
            for(int i=0;i<around;i++)for(int j=0;j<tube;j++)
            {
                float a=i*Mathf.PI*2/around,b=j*Mathf.PI*2/tube,r=.039f+.008f*Mathf.Cos(b);
                vertices[i*tube+j]=new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,.008f*Mathf.Sin(b));
                int k=(i*tube+j)*6,v=i*tube+j,n=((i+1)%around)*tube+j,q=i*tube+(j+1)%tube,p=((i+1)%around)*tube+(j+1)%tube;
                triangles[k]=v;triangles[k+1]=n;triangles[k+2]=q;triangles[k+3]=q;triangles[k+4]=n;triangles[k+5]=p;
            }
            var mesh=new Mesh{name="Esposas_anillo_retro"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        private void OnDisable()
        {
            if(visual!=null)visual.gameObject.SetActive(false);
        }
    }
}
