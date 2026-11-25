#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Lacetania.Roulette
{
    public sealed class FinalReleaseProbe:MonoBehaviour
    {
        private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private static readonly string Folder=Path.GetFullPath("../CapturasQA/FinalRelease");
        private bool smokingDone;
        private void Awake(){DontDestroyOnLoad(gameObject);Application.runInBackground=true;Application.logMessageReceived+=OnLog;}
        private void OnDestroy(){Application.logMessageReceived-=OnLog;Time.timeScale=1;}
        private void OnLog(string message,string stack,LogType type)
        {if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert){Debug.Log("[ReleaseQA] FAILED "+message+"\n"+stack);EditorApplication.Exit(1);}}
        private static void Check(bool value,string message){if(!value)throw new Exception(message);}
        private IEnumerator Start()
        {
            bool smokingOnly=SessionState.GetBool("ReleaseSmokingOnly",false);SessionState.SetBool("ReleaseSmokingOnly",false);
            Directory.CreateDirectory(Folder);yield return null;
            var roster=CharacterRoster.Load();
            Check(roster.characters.Length==4 && roster.Find("albert")?.portrait!=null,"Albert missing from roster/portrait");
            string[] ids={"guille","raul","joan_ramon","albert"};int pairs=0;
            for(int first=0;first<4;first++)for(int second=0;second<4;second++)
            {
                if(first==second)continue;
                Check(!CharacterSession.Choose(roster,ids[first],ids[first]),"Duplicate character allowed");
                Check(CharacterSession.Choose(roster,ids[first],ids[second]),"Valid pair rejected");
                if(!smokingOnly)ClassroomEntrance.Request();yield return SceneManager.LoadSceneAsync("Juego");yield return null;
                var screen=FindFirstObjectByType<GameScreen>();var view=screen.tableView;
                var entry=screen.GetComponent<ClassroomEntrance>();
                if(!smokingOnly)
                {
                Check(entry!=null && entry.Running,"Entrance missing");
                var facing=view.raul.model.forward;
                Check(Vector3.Dot(Vector3.ProjectOnPlane(facing,Vector3.up).normalized,Vector3.forward)>.7f,"Waiting player was not facing away");
                float deadline=Time.unscaledTime+30;
                while(entry.Running && Time.unscaledTime<deadline)yield return null;
                Check(!entry.Running && entry.Turned,"Waiting player did not turn on approach");
                Check(Vector3.Dot(Vector3.ProjectOnPlane(view.raul.model.forward,Vector3.up).normalized,Vector3.back)>.9f,"Waiting orientation did not restore");
                }
                screen.StopAllCoroutines();screen.enabled=false;
                var match=(MatchState)typeof(GameScreen).GetField("state",Private).GetValue(screen);
                view.ResetFigures();view.HideLoadPreview();
                Check(GameObject.Find("Sala_Profesores_Definitiva")!=null && FindFirstObjectByType<ServerRackAmbient>()!=null,"Final room/rack missing");
                Check(view.itemPlayback.sources[3].GetComponentsInChildren<SkinnedMeshRenderer>(true).Length==0,"Smoking take contains a fixed Raul mesh");
                Time.timeScale=2;
                for(int seat=0;seat<2;seat++)
                {
                    match.currentPlayer=seat;view.SetSeat(seat);view.players[seat].gameObject.SetActive(true);
                    view.PreviewTarget(seat,seat);yield return new WaitForSeconds(.8f);
                    var actor=seat==0?view.guille:view.raul;
                    Vector3 point=view.tableCamera.WorldToScreenPoint(actor.head.position+Vector3.up*.055f);
                    typeof(GameScreen).GetField("aiming",Private).SetValue(screen,true);
                    typeof(GameScreen).GetField("pendingTarget",Private).SetValue(screen,seat);
                    var zone=screen.HitPosition(point);
                    Check(zone!=null && zone.owner==seat && zone.role==WorldHotspot.Role.SelfTarget,"Head targeting broke with selected pair");
                    typeof(GameScreen).GetField("aiming",Private).SetValue(screen,false);
                    view.ResetFigures();view.SetSeat(seat);
                    match.players[seat].items.Clear();match.players[seat].items.Add(ItemKind.Esposas);
                    match.cuffUsedThisTurn=false;match.awaitingReload=match.awaitingNextRound=false;match.winner=-1;
                    match.magazine.Clear();match.magazine.AddRange(new[]{Shell.Live,Shell.Blank,Shell.Live});
                    Check(match.UseItem(seat,0),"Cuffs use failed");view.RefreshHealth(match);
                    var victim=seat==0?view.raul:view.guille;
                    var cuffs=victim.GetComponent<HandcuffPose>();
                    view.cameraRig.ItemAction(victim);yield return new WaitForSeconds(.85f);
                    Check(cuffs.Cuffed && cuffs.Visible,"Cuffs did not persist on wrists");
                    Check(victim.leftHand.position.y>.90f && victim.rightHand.position.y>.90f,"Cuffed hand penetrated tabletop");
                    Check(Vector3.Distance(victim.leftHand.position,victim.rightHand.position)<.32f,"Cuffed wrists are not linked");
                    if(first==0)Capture("Esposas_"+(seat==0?ids[second]:ids[first])+".png");
                    match.PassTurn();Check(match.currentPlayer==seat && !match.skipNext[match.Other],"Cuffs changed original skip-turn mechanic");
                    view.RefreshHealth(match);yield return new WaitForSeconds(.8f);Check(!cuffs.Visible,"Expired cuffs stayed visible");
                    view.SetSeat(seat);view.ResetFigures();
                    match.players[seat].items.Clear();match.players[seat].items.Add(ItemKind.Porro);view.RefreshItems(match);
                    var slot=view.itemSlots.First(s=>s.owner==seat && s.index==0);var originalSkin=actor.model.GetComponentInChildren<SkinnedMeshRenderer>();
                    int cues=0;smokingDone=false;
                    StartCoroutine(Smoke(view,slot.modelInstance,seat,()=>cues++));
                    float sampled=0;bool contact=false;
                    while(!smokingDone)
                    {
                        sampled+=Time.deltaTime;
                        if(!contact && sampled>1.8f)
                        {
                            contact=true;
                            var holder=actor.model.Find("Animacion_objeto_en_uso");
                            var cigar=holder.GetComponentsInChildren<MeshRenderer>().First(r=>r.name=="Item_Fumar");
                            float distance=Vector3.Distance(cigar.bounds.center,actor.head.position+actor.model.forward*.115f+Vector3.up*.025f);
                            Debug.Log($"[ReleaseQA] smoke contact {ids[first]}/{ids[second]} seat={seat} distance={distance:F3}");
                            Check(distance<.26f,"Cigarette missed mouth during inhalation");
                            Check(originalSkin.enabled,"Selected character hidden/replaced during smoking");
                            if(first==0 || second==0)Capture("Fumar_"+(seat==0?ids[first]:ids[second])+".png");
                        }
                        yield return null;
                    }
                    Check(cues==1 && contact,"Smoking cue timing or completion failed");
                    yield return new WaitForSeconds(2.1f);
                    Check(actor.model.Find("Animacion_objeto_en_uso")==null,"Smoking holder not cleaned up");
                    var residue=view.GetComponent<SmokingResidue>();
                    Check(residue!=null && residue.HasFor(actor) && residue.LowestFor(actor)>=actor.tableSurfaceHeight-.001f,"Spent cigarette/lighter vanished or penetrated table");
                    view.ResetFigures();view.SetSeat(seat);
                    if(smokingOnly)continue;
                    int shot=0;bool finished=false;
                    view.Aim(seat);yield return new WaitForSeconds(1.9f);
                    view.Fire(seat,1-seat,true,1,()=>shot++,()=>finished=true);
                    float timeout=Time.unscaledTime+18;
                    while(!finished && Time.unscaledTime<timeout)yield return null;
                    Check(finished && shot==1,"Selected character gun/fire/revival failed");
                    view.ResetFigures();view.RefreshHealth(match);
                    Debug.Log($"[ReleaseQA] PASS {ids[first]}/{ids[second]} seat={seat}: aim, cuffs/expiry, smoking, shot and revival");
                }
                Time.timeScale=1;pairs++;
                Debug.Log($"[ReleaseQA] PAIR {pairs}/12 complete");
            }
            Debug.Log(smokingOnly?"[ReleaseQA] PASS SMOKING AND CUFFS: ALL 12 PAIRS / 24 SEATS / TABLE SUPPORT / RESIDUE CLEANUP":"[ReleaseQA] PASS ALL 12 DISTINCT PAIRS, 24 SEAT ACTION SETS");EditorApplication.Exit(0);
        }
        private IEnumerator Smoke(TableView view,GameObject prop,int seat,Action cue)
        {yield return view.PresentItemUse(prop,ItemKind.Porro,seat,cue);smokingDone=true;}
        private static void Capture(string name){if(!Application.isBatchMode)ScreenCapture.CaptureScreenshot(Path.Combine(Folder,name));}
    }
}
#endif
