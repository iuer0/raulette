using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lacetania.Roulette;
using SemestreFinal.Menu;
namespace Lacetania.Editor
{
    public static class FinalReleaseSetup
    {
        public static void Integrate()
        {
            AssetDatabase.Refresh();
            const string cuffPath="Assets/Juego/Resources/CuffMetal.mat";
            var cuff=AssetDatabase.LoadAssetAtPath<Material>(cuffPath);
            if(cuff==null){cuff=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(cuff,cuffPath);}
            cuff.color=new Color(.22f,.24f,.24f);cuff.SetFloat("_Metallic",.68f);cuff.SetFloat("_Smoothness",.32f);EditorUtility.SetDirty(cuff);
            var game=EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            var view=Object.FindFirstObjectByType<TableView>();
            CharacterSelectionSetup.Configure(view);
            ItemAnimationImport.Configure(view);
            FinalRoomBuilder.Configure();
            if(GameObject.Find("Silla_Jugador1")==null || GameObject.Find("Silla_Jugador2")==null || GameObject.Find("Mesa_De_Juego")==null)
                throw new System.Exception("La reconstrucción ha ocultado la zona de juego");
            EditorSceneManager.MarkSceneDirty(game);EditorSceneManager.SaveScene(game);AssetDatabase.SaveAssets();
            var menu=EditorSceneManager.OpenScene("Assets/SemestreFinal/Scenes/MainMenu.unity");
            var old=GameObject.Find("Aula_Fondo_Menu");if(old!=null)Object.DestroyImmediate(old);
            EntranceArtSetup.ApplyToMenu();
            var rig=Object.FindFirstObjectByType<MenuCameraRig>();var data=new SerializedObject(rig);
            data.FindProperty("swayPositionAmplitude").floatValue=.009f;
            data.FindProperty("swayRotationAmplitude").floatValue=.32f;data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(menu);EditorSceneManager.SaveScene(menu);AssetDatabase.SaveAssets();
            Debug.Log("[FinalRelease] Albert, fumar, sala real, rack, menús y créditos integrados");
        }
        public static void Polish()
        {
            foreach(string path in new[]{"Assets/Juego/Scenes/Juego.unity","Assets/SemestreFinal/Scenes/MainMenu.unity"})
            {
                var scene=EditorSceneManager.OpenScene(path);
                var room=GameObject.Find("Sala_Profesores_Definitiva");
                if(room!=null)
                {
                    foreach(var label in room.GetComponentsInChildren<TMPro.TMP_Text>())
                    {
                        label.textWrappingMode=TMPro.TextWrappingModes.NoWrap;label.enableAutoSizing=true;label.fontSizeMin=.3f;label.fontSizeMax=1.6f;EditorUtility.SetDirty(label);
                    }
                    foreach(var renderer in room.GetComponentsInChildren<MeshRenderer>())
                    {
                        if(renderer.GetComponent<TMPro.TMP_Text>()==null && !renderer.name.StartsWith("LED_"))
                            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,StaticEditorFlags.BatchingStatic);
                        foreach(var material in renderer.sharedMaterials)
                            if(material!=null){material.enableInstancing=true;EditorUtility.SetDirty(material);}
                    }
                }
                var view=Object.FindFirstObjectByType<TableView>();
                if(view!=null){view.itemModels[0]=null;view.itemMaterials[0]=null;EditorUtility.SetDirty(view);}
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            PlayerSettings.productName="Raulette";PlayerSettings.bundleVersion="1.0.0";
            const string iconPath="Assets/Juego/Textures/RauletteIcon.asset";
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
            if(icon==null)
            {
                icon=new Texture2D(128,128,TextureFormat.RGBA32,false){name="Raulette",filterMode=FilterMode.Point};
                string[] letter={"11110","10001","10001","11110","10100","10010","10001"};
                for(int y=0;y<128;y++)for(int x=0;x<128;x++)
                {
                    float dx=x-63.5f,dy=y-63.5f;
                    Color color=dx*dx+dy*dy<61*61?new Color(.035f,.04f,.035f):Color.clear;
                    int lx=(x-35)/11,ly=(103-y)/11;
                    if(x>=35 && y<=103 && lx>=0 && lx<5 && ly>=0 && ly<7 && letter[ly][lx]=='1')color=new Color(.87f,.82f,.69f);
                    if(y>15 && y<20 && x>31 && x<97)color=new Color(.60f,.16f,.10f);
                    icon.SetPixel(x,y,color);
                }
                icon.Apply();AssetDatabase.CreateAsset(icon,iconPath);
            }
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown,new[]{icon},IconKind.Any);
            AssetDatabase.SaveAssets();Debug.Log("[FinalRelease] Static batching, branding 1.0.0, icon and retired syringe references polished");
        }
        public static void BuildDistribution()
        {
            ValidatePlayableProject.Validate();
            string location=System.IO.Path.GetFullPath("../Distribucion/Raulette-Windows/Raulette.exe");
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(location));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{"Assets/SemestreFinal/Scenes/MainMenu.unity","Assets/Juego/Scenes/Juego.unity"},
                locationPathName=location,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None
            });
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Error al compilar la distribución");
            Debug.Log("[FinalRelease] DISTRIBUTION SUCCESS "+location);
        }
        public static void FinalizeBuild(){Polish();ValidatePlayableProject.BuildWindows();}
    }
}
