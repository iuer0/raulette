#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lacetania.Roulette
{
    // Capture the actual Game View, including IMGUI, rather than a camera-only
    // render which would omit the new side lettering and glow.
    public sealed class ChoicePreviewProbe : MonoBehaviour
    {
        private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private GameScreen screen;
        private object Call(string name,params object[] args) => typeof(GameScreen).GetMethod(name,Private).Invoke(screen,args);
        private IEnumerator Start()
        {
            Application.runInBackground=true;
            AudioListener.volume=0;
            yield return null;
            screen=FindFirstObjectByType<GameScreen>();
            yield return new WaitForSeconds(3.2f);
            Call("AdvanceGate");
            yield return new WaitForSeconds(.8f);
            Call("Click",screen.tableView.gun.GetComponent<WorldHotspot>());
            yield return new WaitForSeconds(1.9f);
            var match=(MatchState)typeof(GameScreen).GetField("state",Private).GetValue(screen);
            screen.enabled=false;
            Vector2 ownPoint=new Vector2(Screen.width*.5f,Screen.height*.16f);
            InputSystem.QueueDeltaStateEvent(Mouse.current.position,ownPoint);
            yield return null;
            var ownTarget=(WorldHotspot)Call("Hit",Mouse.current);
            if(ownTarget==null || ownTarget.role!=WorldHotspot.Role.SelfTarget || ownTarget.owner!=match.currentPlayer)
                throw new System.Exception("[TargetGlow] Lower view did not select self");
            screen.enabled=true;
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../CapturasQA"));
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Brillo_Propio.png"));
            yield return new WaitForSeconds(.5f);
            Vector3 rivalPoint=screen.tableView.tableCamera.WorldToScreenPoint(
                screen.tableView.players[match.Other].position+Vector3.up*1.26f);
            InputSystem.QueueDeltaStateEvent(Mouse.current.position,(Vector2)rivalPoint);
            yield return null;
            var rivalTarget=(WorldHotspot)Call("Hit",Mouse.current);
            if(rivalTarget==null || rivalTarget.role!=WorldHotspot.Role.Body || rivalTarget.owner!=match.Other)
                throw new System.Exception("[TargetGlow] Rival did not select opponent");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Brillo_Rival.png"));
            yield return new WaitForSeconds(.5f);
            Debug.Log("[TargetGlow] PASS lower view selects self and opponent ray selects rival");
            Call("Click",screen.tableView.players[match.Other].GetComponent<WorldHotspot>());
            yield return new WaitForSeconds(1f);
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../CapturasQA/Opciones_Disparo.png"));
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForSeconds(2f);
            if(!File.Exists(path)){Debug.LogError("[ChoicePreview] No se pudo capturar Game View");UnityEditor.EditorApplication.Exit(1);yield break;}
            Debug.Log("[ChoicePreview] Captura de opciones creada: "+path);
            UnityEditor.EditorApplication.Exit(0);
        }
    }
}
#endif
