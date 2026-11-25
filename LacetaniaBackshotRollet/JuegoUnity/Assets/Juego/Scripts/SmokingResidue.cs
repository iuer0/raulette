using System.Collections.Generic;
using UnityEngine;
namespace Lacetania.Roulette
{
    public sealed class SmokingResidue:MonoBehaviour
    {
        private readonly Dictionary<RaulAnimation,GameObject> residues=new();
        internal bool HasFor(RaulAnimation actor)=>residues.TryGetValue(actor,out var root) && root!=null;
        internal float LowestFor(RaulAnimation actor)
        {
            float result=float.PositiveInfinity;
            if(residues.TryGetValue(actor,out var root) && root!=null)
                foreach(var r in root.GetComponentsInChildren<Renderer>())result=Mathf.Min(result,r.bounds.min.y);
            return result;
        }
        internal void Place(RaulAnimation actor,Renderer[] props)
        {
            if(residues.TryGetValue(actor,out var old) && old!=null)Destroy(old);
            var root=new GameObject("Cigarrillo_Apagado_y_Mechero_"+actor.name);root.transform.SetParent(transform,true);
            residues[actor]=root;
            foreach(var renderer in props)
            {
                if(renderer==null || (renderer.name!="Item_Fumar" && renderer.name!="Item_Fumar_2" && renderer.name!="Item_Fumar_3"))continue;
                var mesh=renderer.GetComponent<MeshFilter>();if(mesh==null)continue;
                var go=new GameObject(renderer.name+"_Usado");go.transform.SetParent(root.transform,true);
                go.transform.SetPositionAndRotation(renderer.transform.position,renderer.transform.rotation);go.transform.localScale=renderer.transform.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;go.AddComponent<MeshRenderer>().sharedMaterials=renderer.sharedMaterials;
            }
        }
        public void Clear()
        {
            foreach(var item in residues.Values)if(item!=null)Destroy(item);
            residues.Clear();
        }
    }
}
