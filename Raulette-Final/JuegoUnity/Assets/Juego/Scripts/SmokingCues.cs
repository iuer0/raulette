using System;
using System.Linq;
using UnityEngine;
namespace Lacetania.Roulette
{
    internal sealed class SmokingCues:IDisposable
    {
        [Serializable] private class Cue { public string name;public int frame; }
        [Serializable] private class Timeline { public int fps=30;public Cue[] events; }
        private readonly RaulAnimation actor;
        private readonly Renderer flame,ember;
        private readonly ParticleSystem smoke;
        private readonly Renderer[] props;
        private readonly float lighter,light,inhaling,exhale,extinguish;
        private float nextPuff;
        internal SmokingCues(RaulAnimation actor,GameObject props)
        {
            this.actor=actor;
            var data=Resources.Load<TextAsset>("SmokingEvents");
            var timeline=data!=null?JsonUtility.FromJson<Timeline>(data.text):null;
            float TimeFor(string name,int fallback)=>(timeline?.events?.FirstOrDefault(e=>e.name==name)?.frame-1??fallback-1)/(float)(timeline?.fps??30);
            lighter=TimeFor("ENCENEDOR",42);light=TimeFor("ENCESA",48);inhaling=TimeFor("CALADA",52);
            exhale=TimeFor("FUM",80);extinguish=TimeFor("APAGA",130);
            var meshes=props.GetComponentsInChildren<MeshRenderer>();
            this.props=meshes;
            flame=meshes.FirstOrDefault(r=>r.name=="Item_Fumar_4");
            ember=meshes.FirstOrDefault(r=>r.name=="Item_Fumar_1");
            var root=new GameObject("Humo_Cigarrillo_"+actor.name);
            smoke=root.AddComponent<ParticleSystem>();smoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=smoke.main;main.playOnAwake=false;main.loop=false;main.startLifetime=new ParticleSystem.MinMaxCurve(1.1f,1.9f);
            main.startSpeed=.045f;main.startSize=new ParticleSystem.MinMaxCurve(.017f,.032f);main.maxParticles=36;
            main.simulationSpace=ParticleSystemSimulationSpace.World;main.startColor=new Color(.49f,.51f,.49f,.18f);
            var emission=smoke.emission;emission.enabled=false;
            var shape=smoke.shape;shape.enabled=false;
            var velocity=smoke.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
            velocity.y=new ParticleSystem.MinMaxCurve(.065f,.085f);velocity.x=new ParticleSystem.MinMaxCurve(-.015f,.015f);velocity.z=new ParticleSystem.MinMaxCurve(-.01f,.01f);
            var size=smoke.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.6f,1,3.5f));
            var color=smoke.colorOverLifetime;color.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.7f,.15f),new GradientAlphaKey(0,1)});color.color=gradient;
            var renderer=root.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=actor.flash.GetComponent<MuzzleParticles>().smokeMaterial;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        internal void Advance(float time)
        {
            if(flame!=null)flame.enabled=time>=lighter && time<inhaling;
            if(ember!=null)ember.enabled=time>=light && time<extinguish;
            if(time>=exhale && time<extinguish && time>=nextPuff)
            {
                nextPuff=time+.09f;
                smoke.transform.SetPositionAndRotation(actor.head.position+actor.model.forward*.115f+Vector3.up*.025f,Quaternion.LookRotation(actor.model.forward));
                smoke.Emit(1);
            }
        }
        internal void OffsetPickup(Vector3 offset)
        {
            actor.OffsetItemHand(false,offset);actor.OffsetItemHand(true,offset);
        }
        internal void SupportOnTable(float weight)
        {
            for(int group=0;group<2;group++)
            {
                bool lighterGroup=group==1;
                float bottom=float.PositiveInfinity;Renderer primary=null;
                foreach(var prop in props)
                    if(lighterGroup ? prop.name=="Item_Fumar_3" : prop.name=="Item_Fumar" || prop.name=="Item_Fumar_2")
                    {bottom=Mathf.Min(bottom,prop.bounds.min.y);primary??=prop;}
                float lift=Mathf.Max(0,actor.tableSurfaceHeight+.002f-bottom);
                if(lift<=0 || primary==null)continue;
                bool left=Vector3.Distance(primary.bounds.center,actor.leftHand.position)<Vector3.Distance(primary.bounds.center,actor.rightHand.position);
                foreach(var prop in props)
                    if(lighterGroup ? prop.name=="Item_Fumar_3" || prop.name=="Item_Fumar_4" : prop.name=="Item_Fumar" || prop.name=="Item_Fumar_1" || prop.name=="Item_Fumar_2")
                        prop.transform.position+=Vector3.up*lift;
                actor.OffsetItemHand(left,Vector3.up*(lift*weight));
            }
        }
        internal void LeaveExtinguishedProps(GameObject owner)
        {
            var residue=owner.GetComponent<SmokingResidue>()??owner.AddComponent<SmokingResidue>();residue.Place(actor,props);
        }
        public void Dispose()
        {
            if(smoke!=null){smoke.Stop(false,ParticleSystemStopBehavior.StopEmitting);UnityEngine.Object.Destroy(smoke.gameObject,2f);}
        }
    }
}
