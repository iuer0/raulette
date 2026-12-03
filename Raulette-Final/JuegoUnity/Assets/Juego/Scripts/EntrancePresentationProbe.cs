#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using SemestreFinal.Menu;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace Lacetania.Roulette
{
    public sealed class EntrancePresentationProbe:MonoBehaviour
    {
        private const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        private static readonly string Folder=Path.GetFullPath("../CapturasQA/EntradaReferencia");
        private Mouse mouse;
        private void Awake(){Application.runInBackground=true;DontDestroyOnLoad(gameObject);Application.logMessageReceived+=OnLog;}
        private void OnDestroy()
        {
            Application.logMessageReceived-=OnLog;
            if(mouse!=null && mouse.added)InputSystem.RemoveDevice(mouse);
        }
        private void OnLog(string message,string stack,LogType type)
        {if(type==LogType.Error || type==LogType.Exception){Debug.Log("[EntranceQA] FAILED "+message+"\n"+stack);EditorApplication.Exit(1);}}
        private static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
        private IEnumerator Start()
        {
            Directory.CreateDirectory(Folder);yield return null;
            var bridge=FindFirstObjectByType<MenuConnection>();
            while(bridge.IntroRunning)yield return null;
            Capture("Menu_Principal.png");yield return new WaitForSecondsRealtime(.3f);
            var controller=bridge.controller;
            var options=FindObjectsByType<MenuOption>(FindObjectsSortMode.None);
            mouse=InputSystem.AddDevice<Mouse>();
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            // AJUSTES es la tercera fila desde que existe «EN RED» (PvP, paso 5).
            Vector2 pointer=new Vector2(Screen.width*.5f-400*scale,Screen.height*.5f-74*scale);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer});yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer}.WithButton(MouseButton.Left));
            yield return new WaitForSecondsRealtime(.15f);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer});yield return null;
            Check(controller.IsAtDestination,"Main menu mouse click missed Settings");
            Debug.Log("[EntranceQA] PASS native mouse hover and click in new main menu");
            yield return new WaitForSecondsRealtime(1.9f);Capture("Ajustes_Video.png");
            yield return new WaitForSecondsRealtime(.15f);
            var settings=(MenuSettings)typeof(MenuConnection).GetField("settings",Private).GetValue(bridge);
            settings.ReadPointer(new Vector2(-430,-65),true,false);
            yield return null;Capture("Ajustes_Sonido.png");yield return new WaitForSecondsRealtime(.2f);
            typeof(MenuConnection).GetMethod("ClosePage",Private).Invoke(bridge,null);
            yield return new WaitForSecondsRealtime(1.2f);
            controller.Confirm(options.First(o=>o.OptionKind==MenuOption.Kind.Credits));
            yield return new WaitForSecondsRealtime(2.2f);Capture("Creditos.png");
            typeof(MenuConnection).GetMethod("ClosePage",Private).Invoke(bridge,null);
            yield return new WaitForSecondsRealtime(1.2f);
            controller.Confirm(options.First(o=>o.OptionKind==MenuOption.Kind.Play));
            yield return new WaitForSecondsRealtime(.3f);Capture("Personajes.png");
            if(SessionState.GetBool("EntranceMenuPreview",false))
            {
                SessionState.SetBool("EntranceMenuPreview",false);
                yield return new WaitForSecondsRealtime(.3f);
                Debug.Log("[EntranceQA] PASS final menu preview");EditorApplication.Exit(0);yield break;
            }
            bridge.Selection.Select(2);bridge.Selection.Confirm();yield return new WaitForSecondsRealtime(.3f);
            bridge.Selection.Select(0);bridge.Selection.Confirm();yield return new WaitForSecondsRealtime(.3f);
            if(bridge.Tutorial.Visible){Capture("Tutorial.png");bridge.Tutorial.ReadPointer(new Vector2(-390,230));}
            float timeout=Time.unscaledTime+10;
            while(SceneManager.GetActiveScene().name!="Juego" && Time.unscaledTime<timeout)yield return null;
            Check(SceneManager.GetActiveScene().name=="Juego","Play did not load classroom");yield return null;
            for(int pair=0;pair<3;pair++)
            {
                if(pair>0)
                {
                    var ids=new[]{"guille","raul","joan_ramon"};
                    CharacterSession.Choose(CharacterRoster.Load(),ids[pair-1],ids[pair]);
                    ClassroomEntrance.Request();yield return SceneManager.LoadSceneAsync("Juego");yield return null;
                }
                var screen=FindFirstObjectByType<GameScreen>();var view=screen.tableView;
                var entry=screen.GetComponent<ClassroomEntrance>();
                Check(entry!=null && entry.Running,"Entrance did not start");
                Check(view.raul.gameObject.activeSelf && !view.guille.gameObject.activeSelf,"Player 2 was not seated while player 1 entered");
                var selected=view.GetComponent<CharacterSeatSetup>().available;
                Check(selected.First(c=>c.id==CharacterSession.PlayerTwo).actor==view.raul,"Wrong selected player 2");
                var match=(MatchState)typeof(GameScreen).GetField("state",Private).GetValue(screen);
                int shells=match.magazine.Count;
                typeof(GameScreen).GetMethod("AdvanceGate",Private).Invoke(screen,null);
                Check((bool)typeof(GameScreen).GetField("pendingGate",Private).GetValue(screen),"Entry accepted game input");
                var chair=GameObject.Find("Silla_Jugador1").transform;Vector3 home=chair.position;
                Vector3 previous=view.tableCamera.transform.position;float maxStep=0,elapsed=0;
                int capture=0;
                float deadline=Time.unscaledTime+25;
                while(entry.Running && Time.unscaledTime<deadline)
                {
                    float dt=Time.unscaledDeltaTime;
                    if(dt<.1f)maxStep=Mathf.Max(maxStep,Vector3.Distance(previous,view.tableCamera.transform.position));
                    previous=view.tableCamera.transform.position;
                    elapsed+=dt;
                    if(pair==0 && elapsed>new[]{.7f,3.5f,6.8f,8.7f,11.6f}[Mathf.Min(capture,4)] && capture<5)
                        Capture("Entrada_"+(capture++)+".png");
                    yield return null;
                }
                Check(!entry.Running && entry.Progress==1,"Entrance never completed");
                Check(maxStep<.35f,"Camera snapped along entrance path");
                Check(Vector3.Distance(chair.position,home)<.001f && !view.EntranceActive,"Chair/arms did not restore");
                Check(match.magazine.Count==shells && !(bool)typeof(GameScreen).GetField("pendingGate",Private).GetValue(screen),"Entry changed gameplay state");
                Debug.Log($"[EntranceQA] PASS selected pair {CharacterSession.PlayerOne}/{CharacterSession.PlayerTwo}, camera path, chair restore, input lock and first load");
            }
            Debug.Log("[EntranceQA] PASS menu settings, credits, selector, tutorial and three dynamic entrances");
            EditorApplication.Exit(0);
        }
        private static void Capture(string name){if(!Application.isBatchMode)ScreenCapture.CaptureScreenshot(Path.Combine(Folder,name));}
    }
}
#endif
