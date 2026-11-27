#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Lacetania.Roulette
{
    public sealed class TargetPickingProbe : MonoBehaviour
    {
        private const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        private void Awake() { DontDestroyOnLoad(gameObject); Application.runInBackground=true; Application.logMessageReceived+=OnLog; }
        private void OnDestroy()=>Application.logMessageReceived-=OnLog;
        private void OnLog(string message,string stack,LogType type)
        {
            if (type==LogType.Error || type==LogType.Exception) { Debug.Log("[TargetQA] FAILED "+message+"\n"+stack); EditorApplication.Exit(1); }
        }
        private static void Check(bool value,string message) { if(!value)throw new Exception(message); }
        private IEnumerator Start()
        {
            yield return null;
            string[] ids={"guille","raul","joan_ramon"};
            for(int pair=0;pair<3;pair++)
            {
                CharacterSession.Choose(CharacterRoster.Load(),ids[pair],ids[(pair+1)%3]);
                yield return SceneManager.LoadSceneAsync("Juego"); yield return null;
                var screen=FindFirstObjectByType<GameScreen>();
                screen.StopAllCoroutines();screen.enabled=false;
                var view=screen.tableView;
                var match=(MatchState)typeof(GameScreen).GetField("state",Private).GetValue(screen);
                foreach(string field in new[]{"gate","pendingGate","awaitingItemRead"})typeof(GameScreen).GetField(field,Private).SetValue(screen,false);
                typeof(GameScreen).GetField("aiming",Private).SetValue(screen,true);
                for(int seat=0;seat<2;seat++)for(int target=0;target<2;target++)
                {
                    match.currentPlayer=seat;
                    view.SetSeat(seat);
                    view.players[seat].gameObject.SetActive(true);
                    view.PreviewTarget(seat,target);
                    typeof(GameScreen).GetField("pendingTarget",Private).SetValue(screen,target);
                    yield return new WaitForSecondsRealtime(1.2f);
                    var actor=target==0?view.guille:view.raul;
                    Vector3 shoulders=(actor.leftUpperArm.position+actor.rightUpperArm.position)*.5f;
                    foreach(var point in new[]{actor.head.position+Vector3.up*.055f,shoulders-Vector3.up*.1f})
                    {
                        var pixel=view.tableCamera.WorldToScreenPoint(point);
                        Check(pixel.z>0,"Target behind camera");
                        var zone=screen.HitPosition(pixel);
                        Check(zone!=null && zone.owner==target && zone.role==(seat==target?WorldHotspot.Role.SelfTarget:WorldHotspot.Role.Body),
                            $"Head/chest missed pair={pair} seat={seat} target={target}");
                    }
                    Debug.Log($"[TargetQA] PASS pair={pair} seat={seat} target={target} head and chest after camera transition");
                }
                // Exercise the same click resolver with a projected head hit, rather than a preselected hotspot.
                match.currentPlayer=1;
                match.magazine.Clear();match.magazine.AddRange(new[]{Shell.Live,Shell.Blank,Shell.Live});
                match.players[1].health=2;
                typeof(GameScreen).GetField("confirmAfter",Private).SetValue(screen,0f);
                typeof(GameScreen).GetField("interactionUntil",Private).SetValue(screen,0f);
                var self=screen.HitPosition(view.tableCamera.WorldToScreenPoint(view.raul.head.position+Vector3.up*.055f));
                typeof(GameScreen).GetMethod("Click",Private).Invoke(screen,new object[]{self});
                Check(match.magazine.Count==2 && match.players[1].health==1,"Head click did not fire at self exactly once");
            }
            Debug.Log("[TargetQA] PASS all three models in both seats, self head click damage");
            EditorApplication.Exit(0);
        }
    }
}
#endif
