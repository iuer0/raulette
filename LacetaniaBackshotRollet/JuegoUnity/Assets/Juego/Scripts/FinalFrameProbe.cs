#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Lacetania.Roulette
{
    public sealed class FinalFrameProbe:MonoBehaviour
    {
        private void Awake(){Application.runInBackground=true;DontDestroyOnLoad(gameObject);Application.logMessageReceived+=OnLog;}
        private void OnDestroy()=>Application.logMessageReceived-=OnLog;
        private void OnLog(string message,string stack,LogType type)
        {if(type==LogType.Error || type==LogType.Exception){Debug.Log("[FrameQA] FAILED "+message+stack);EditorApplication.Exit(1);}}
        private IEnumerator Start()
        {
            yield return null;var bridge=FindFirstObjectByType<MenuConnection>();
            while(bridge.IntroRunning)yield return null;
            yield return new WaitForSecondsRealtime(.5f);yield return Measure("MENU");
            CharacterSession.Choose(CharacterRoster.Load(),"albert","guille");ClassroomEntrance.Request();
            yield return SceneManager.LoadSceneAsync("Juego");yield return null;
            var screen=FindFirstObjectByType<GameScreen>();while(screen.EntranceRunning)yield return null;
            var rack=FindFirstObjectByType<ServerRackAmbient>();rack.sparks.Emit(3);
            yield return Measure("GAME_WITH_RACK");
            Debug.Log("[FrameQA] PASS no runtime errors during menu, dynamic encounter and final room performance sample");EditorApplication.Exit(0);
        }
        private static IEnumerator Measure(string name)
        {
            var values=new List<float>();float deadline=Time.unscaledTime+3.5f;
            while(Time.unscaledTime<deadline){values.Add(Time.unscaledDeltaTime*1000);yield return null;}
            values.Sort();
            Debug.Log($"[FrameQA] {name} frames={values.Count} median={values[values.Count/2]:F2}ms p95={values[(int)((values.Count-1)*.95f)]:F2}ms peak={values[values.Count-1]:F2}ms memoryMB={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576}");
        }
    }
}
#endif
