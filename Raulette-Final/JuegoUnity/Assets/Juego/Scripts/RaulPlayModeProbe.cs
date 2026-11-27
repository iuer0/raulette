#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Lacetania.Roulette
{
    // Editor-only integration probe: run the actual presentation coroutines.
    public sealed class RaulPlayModeProbe : MonoBehaviour
    {
        private TableView view;
        private void Awake()
        {
            view = FindFirstObjectByType<TableView>();
            FindFirstObjectByType<GameScreen>().enabled = false;
            Application.logMessageReceived += OnLog;
        }
        private void OnLog(string message, string trace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error)
            {
                Debug.Log("[RaulPlayQA] FAILED: "+message+" "+trace);
                UnityEditor.EditorApplication.Exit(1);
            }
        }
        private void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("[RaulPlayQA] " + message);
        }
        private void Capture(string name)
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath,"../../CapturasQA"));
            var rt = new RenderTexture(1280,720,24);
            view.tableCamera.targetTexture = rt;
            view.tableCamera.Render(); view.tableCamera.Render();
            RenderTexture.active = rt;
            var image = new Texture2D(1280,720,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
            File.WriteAllBytes(Path.Combine(folder,"Play_"+name+".png"),image.EncodeToPNG());
            RenderTexture.active=null;view.tableCamera.targetTexture=null;
            Destroy(image);Destroy(rt);
        }
        private void Ray(Vector3 point, WorldHotspot.Role role, WorldHotspot expected = null)
        {
            Physics.SyncTransforms();
            var ray = new UnityEngine.Ray(view.tableCamera.transform.position, point-view.tableCamera.transform.position);
            Check(Physics.Raycast(ray, out var hit,20) && hit.collider.GetComponentInParent<WorldHotspot>()?.role == role &&
                  (expected==null || hit.collider.GetComponentInParent<WorldHotspot>()==expected),
                "Target not clickable: " + role + " expected="+(expected!=null ? expected.name : "role")+" eye="+view.tableCamera.transform.position+" target="+point+" gun="+view.gun.GetComponent<Collider>().bounds+" hitPoint="+hit.point+" hit=" + (hit.collider != null ? hit.collider.name : "none"));
        }
        private IEnumerator Start()
        {
            yield return null;
            var preview=new MatchState();preview.StartMatch();
            foreach(var player in preview.players)
            {
                player.items.Clear();
                foreach(ItemKind kind in Enum.GetValues(typeof(ItemKind))) player.items.Add(kind);
                player.items.Add(ItemKind.Pildoras);
            }
            view.RefreshItems(preview);
            view.ShowLoadPreview(preview);
            for(int seat=0;seat<2;seat++)
            {
                view.SetSeat(seat);
                view.cameraRig.SetSeat(seat,true);
                yield return new WaitForSeconds(.65f);
                Capture("Aula_Asiento_J"+(seat+1));
                for(int slot=0;slot<16;slot++)
                    Ray(view.itemSlots[slot].transform.position+Vector3.up*.05f,WorldHotspot.Role.Item,view.itemSlots[slot]);
            }
            // Check the revised dolly shots against the small table as well.
            view.FocusItem(view.itemSlots[8].transform.position);
            yield return new WaitForSeconds(.45f);
            Ray(view.itemSlots[8].transform.position+Vector3.up*.05f,WorldHotspot.Role.Item,view.itemSlots[8]);
            Capture("Aula_Detalle_Objeto");
            view.FocusHealth(1);
            yield return new WaitForSeconds(.5f);
            var healthScreen=view.tableCamera.WorldToViewportPoint(view.lifeBars[1].position);
            Check(healthScreen.z>0 && healthScreen.x>.1f && healthScreen.x<.9f && healthScreen.y>.1f && healthScreen.y<.9f,
                "Health zoom lost its target");
            Capture("Aula_Detalle_Vidas");
            view.PresentReload();
            yield return new WaitForSeconds(.5f);
            Capture("Aula_Recarga");
            view.ReturnOverview();
            yield return new WaitForSeconds(.65f);
            view.HideLoadPreview();
            view.SetSeat(1);
            yield return new WaitForSeconds(.6f);
            Capture("Raul_Asiento_J2");
            view.Aim(1);
            yield return new WaitForSeconds(.85f);
            Capture("Raul_Coger");
            yield return new WaitForSeconds(1.05f);
            Check(Mathf.Abs(view.raul.frame - 45) < .1f, "Pickup did not stop at aim pose");
            Check(!view.gun.gameObject.activeSelf && view.raul.animatedGun.gameObject.activeSelf,"Duplicated gun");
            Ray(view.players[0].position + Vector3.up*1.26f, WorldHotspot.Role.Body);
            foreach (var spot in FindObjectsByType<WorldHotspot>(FindObjectsSortMode.None))
                if (spot.role == WorldHotspot.Role.SelfTarget && spot.owner == 1) Ray(spot.transform.position, WorldHotspot.Role.SelfTarget);
            Ray(view.raul.animatedGun.GetComponent<Renderer>().bounds.center,WorldHotspot.Role.Gun);
            Capture("Raul_Apuntar");
            view.ReturnOverview();
            yield return new WaitForSeconds(1.2f);
            Check(view.gun.gameObject.activeSelf && !view.raul.animatedGun.gameObject.activeSelf,"Cancel did not restore gun");
            for (int test=0; test<8;test++)
            {
                int shooter = test<4 ? 1 : 0;
                bool self = test%4>=2;
                bool live = test%2==1;
                var actor=shooter==0 ? view.guille : view.raul;
                int shotCalls=0, finishCalls=0;
                float firedAt=0;
                Vector3 positionAtShot=Vector3.zero;
                view.ResetFigures();
                view.SetSeat(shooter);
                yield return new WaitForSeconds(.6f);
                view.Aim(shooter);
                // Include a target click before pickup finishes.
                yield return new WaitForSeconds(test==0 ? .5f : 1.9f);
                view.Fire(shooter,self ? shooter : 1-shooter,live,1,()=> {
                    shotCalls++;
                    Check(Mathf.Abs(actor.frame-55)<.1f,"Shot out of sync");
                    firedAt=Time.time;
                    positionAtShot=actor.head.position;
                    StartCoroutine(ShotCapture("Caso_"+test, actor, live));
                },()=>finishCalls++);
                float deadline=Time.time+12;
                if (self && live)
                {
                    while (shotCalls==0 && Time.time<deadline) yield return null;
                    while (Time.time<firedAt+.15f) yield return null;
                    Check(Vector3.Distance(actor.head.position, positionAtShot)>.03f,
                        "Character did not react immediately to the self-shot");
                }
                while(finishCalls==0 && Time.time<deadline) yield return null;
                Check(shotCalls==1 && finishCalls==1,"Shot/finish callback count incorrect, case " + test);
                Check(view.gun.gameObject.activeSelf,"Table gun missing after shot");
                Check(!actor.flash.gameObject.activeSelf && !actor.flashLight.enabled,"Flash stuck on");
                Debug.Log("[RaulPlayQA] PASS case="+test+" shooter="+shooter+" self="+self+" live="+live);
            }
            Debug.Log("[RaulPlayQA] PASS 32 inventory raycasts, item/health/reload cameras, pickup, cancellation, both characters and targets, eight shot paths and frame-55 cue");
            UnityEditor.EditorApplication.Exit(0);
        }
        private IEnumerator ShotCapture(string name, RaulAnimation actor, bool live)
        {
            yield return null;
            if (!live)
            {
                var muzzle = actor.flash.GetComponent<MuzzleParticles>();
                Check(muzzle.Smoke.particleCount > 0 && muzzle.Flame.particleCount == 0 && !muzzle.burstLight.enabled,
                    "A blank shot must emit smoke alone");
            }
            Capture(name);
        }
    }
}
#endif
