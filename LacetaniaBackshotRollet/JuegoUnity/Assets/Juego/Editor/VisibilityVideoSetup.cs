using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace Lacetania.Editor
{
    public static class VisibilityVideoSetup
    {
        public static void ConfigureRoom(Transform room,Vector3 offset)
        {
            for(int i=0;i<3;i++)
            {
                string name="Rebote_Aula_"+i;var lamp=room.Find(name);
                if(lamp==null){lamp=new GameObject(name).transform;lamp.SetParent(room,true);}
                lamp.position=offset+new Vector3(i==1?-.25f:.20f,2.25f,-6.2f+i*3.0f);
                var light=lamp.GetComponent<Light>();
                if(light==null)light=lamp.gameObject.AddComponent<Light>();
                light.type=LightType.Point;light.intensity=i==2?1.25f:1.55f;light.range=4.8f;
                light.color=i==2?new Color(.82f,.76f,.66f):new Color(.70f,.75f,.78f);
                light.shadows=LightShadows.None;light.lightmapBakeType=LightmapBakeType.Realtime;
                EditorUtility.SetDirty(light);
            }
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.17f,.18f,.19f);
            RenderSettings.ambientEquatorColor=new Color(.12f,.125f,.13f);
            RenderSettings.ambientGroundColor=new Color(.065f,.060f,.055f);
            RenderSettings.reflectionIntensity=.30f;
        }
        public static void Apply()
        {
            Lacetania.Roulette.VideoSettingsQA.Run();
            var game=EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            ConfigureRoom(GameObject.Find("Aula_Profesores_Referencia").transform,Vector3.zero);
            EditorSceneManager.MarkSceneDirty(game);EditorSceneManager.SaveScene(game);
            var menu=EditorSceneManager.OpenScene("Assets/SemestreFinal/Scenes/MainMenu.unity");
            ConfigureRoom(GameObject.Find("Aula_Fondo_Menu").transform,Vector3.right*50);
            EditorSceneManager.MarkSceneDirty(menu);EditorSceneManager.SaveScene(menu);AssetDatabase.SaveAssets();
            Debug.Log("[Visibility] Soft room fill and ambient illumination saved in game and menu");
        }
    }
}
