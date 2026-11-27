using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lacetania.Editor
{
    public static class AulaEnvironment
    {
        public const string SourceScene = "Assets/Juego/Environment/Aula/Source/Scenes/AulaProfesores.unity";

        public static float TableSurfaceHeight(Transform table)
        {
            var top = table.Find("Superficie_Gastada") ?? table.Find("Tablero");
            return top.GetComponent<Renderer>().bounds.max.y;
        }

        public static void SeatRounds(Transform table, Transform[] rounds)
        {
            float height = TableSurfaceHeight(table);
            foreach (var round in rounds)
            {
                float bottom = float.PositiveInfinity;
                foreach (var renderer in round.GetComponentsInChildren<Renderer>(true))
                    if (renderer.enabled) bottom = Mathf.Min(bottom, renderer.bounds.min.y);
                if (float.IsPositiveInfinity(bottom)) throw new Exception("Bala visual sin malla: " + round.name);
                round.position += Vector3.up * (height - bottom);
            }
        }
        public static Transform Create(Scene destination)
        {
            var source = EditorSceneManager.OpenScene(SourceScene,OpenSceneMode.Additive);
            SceneManager.SetActiveScene(destination);
            var stage = new GameObject("Aula_Profesores_Referencia").transform;
            stage.position = new Vector3(-2.6f,0,-8.3f);
            foreach (var original in source.GetRootGameObjects())
            {
                if (original.name != "Arquitectura" && original.name != "Mobiliario" &&
                    original.name != "Exterior_Noche" && original.name != "Zona_De_Juego" &&
                    original.name != "Iluminacion") continue;
                var copy = UnityEngine.Object.Instantiate(original);
                copy.name = original.name;
                SceneManager.MoveGameObjectToScene(copy,destination);
                copy.transform.SetParent(stage,false);
                foreach (var t in copy.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                foreach (var t in copy.GetComponentsInChildren<Transform>(true))
                    if (t != null && (t.name == "Rival_Profesor" || t.name == "Jugador1_Placeholder"))
                        UnityEngine.Object.DestroyImmediate(t.gameObject);
                foreach (var camera in copy.GetComponentsInChildren<Camera>(true)) UnityEngine.Object.DestroyImmediate(camera.gameObject);
                foreach (var audio in copy.GetComponentsInChildren<AudioListener>(true)) UnityEngine.Object.DestroyImmediate(audio);
                foreach (var light in copy.GetComponentsInChildren<Light>(true))
                {
                    light.lightmapBakeType=LightmapBakeType.Realtime;
                    light.shadows=LightShadows.None;
                }
            }
            EditorSceneManager.CloseScene(source,true);
            var table = GameObject.Find("Mesa_De_Juego");
            if (table == null) throw new Exception("El aula no contiene Mesa_De_Juego");
            var board=table.transform.Find("Tablero");
            if (board.GetComponent<BoxCollider>() == null) board.gameObject.AddComponent<BoxCollider>();
            GameObject.Find("Silla_Jugador1").transform.position=new Vector3(0,0,-.92f);
            GameObject.Find("Silla_Jugador2").transform.position=new Vector3(0,0,.92f);
            Debug.Log("[Aula] Escenario importado a escala 1 m; mesa 1,05 x 1,30 m, superficie 0,902 m, sillas ajustadas a z +/-0,92 m.");
            return table.transform;
        }
    }
}
