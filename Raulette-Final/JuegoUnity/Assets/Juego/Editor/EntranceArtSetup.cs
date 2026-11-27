using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
using UnityEngine.SceneManagement;
using SemestreFinal.Menu;
namespace Lacetania.Editor
{
    public static class EntranceArtSetup
    {
        public static void ApplyToMenu()
        {
            var menu=SceneManager.GetActiveScene();
            var background=GameObject.Find("Aula_Fondo_Menu");
            if(background==null)
            {
                var source=EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity",OpenSceneMode.Additive);
                var original=source.GetRootGameObjects().First(o=>o.name=="Aula_Profesores_Referencia");
                background=Object.Instantiate(original);
                SceneManager.MoveGameObjectToScene(background,menu);
                background.name="Aula_Fondo_Menu";
                background.transform.position+=Vector3.right*50;
                EditorSceneManager.CloseScene(source,true);
                SceneManager.SetActiveScene(menu);
                var red=new GameObject("Reflejo_Rojo_Menu");SceneManager.MoveGameObjectToScene(red,menu);
                red.transform.SetParent(background.transform,true);
                red.transform.position=new Vector3(51.9f,1.7f,-1.4f);
                var light=red.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(.73f,.13f,.055f);
                light.intensity=.7f;light.range=3.8f;light.shadows=LightShadows.None;
            }
            for(int i=0;i<2;i++)
            {
                string name="Lectura_Aula_Menu_"+i;
                var lamp=background.transform.Find(name);
                if(lamp==null){lamp=new GameObject(name).transform;lamp.SetParent(background.transform,true);}
                lamp.position=new Vector3(50.15f,2.35f,i==0?-4.8f:-.8f);
                var light=lamp.GetComponent<Light>();if(light==null)light=lamp.gameObject.AddComponent<Light>();
                light.type=LightType.Point;light.range=6f;light.intensity=i==0?1.35f:1.1f;
                light.color=new Color(.80f,.70f,.54f);light.shadows=LightShadows.None;
            }
            var rig=Object.FindFirstObjectByType<MenuCameraRig>();
            VisibilityVideoSetup.ConfigureRoom(background.transform,Vector3.right*50);
            rig.transform.position=new Vector3(50.95f,1.66f,-6.8f);
            rig.transform.rotation=Quaternion.LookRotation(new Vector3(49.8f,1.24f,.1f)-rig.transform.position);
            EditorUtility.SetDirty(rig);
        }
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene("Assets/SemestreFinal/Scenes/MainMenu.unity");
            ApplyToMenu();EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("[EntranceArt] Menu classroom background and wide camera saved");
        }
        public static void Audit()
        {
            foreach(var path in new[]{"Assets/Juego/Scenes/Juego.unity","Assets/SemestreFinal/Scenes/MainMenu.unity"})
            {
                var scene=EditorSceneManager.OpenScene(path);
                Debug.Log("[EntranceAudit] "+path);
                foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                    if(t.name.Contains("Puerta") || t.name.Contains("Mesa_De_Juego") || t.name.Contains("Silla_Jugador") || t.name=="PlayerHead")
                        Debug.Log("[EntranceAudit] "+t.name+" "+t.position+" "+t.eulerAngles);
                foreach(var root in scene.GetRootGameObjects())Debug.Log("[EntranceAudit] ROOT "+root.name+" "+root.transform.position);
            }
        }
    }
}
