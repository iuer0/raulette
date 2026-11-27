#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
namespace Lacetania.Roulette
{
    public static class VideoSettingsQA
    {
        static void Check(bool pass,string label){if(!pass)throw new Exception("[VideoQA] "+label);Debug.Log("[VideoQA] PASS "+label);}
        static Resolution Mode(int w,int h,uint n,uint d=1)=>new Resolution{width=w,height=h,refreshRateRatio=new RefreshRate{numerator=n,denominator=d}};
        public static void Run()
        {
            var current=Mode(1920,1080,60);
            var catalog=new VideoModeCatalog(new[]{current,current,Mode(1920,1080,60000,1001),Mode(1280,720,120),Mode(0,0,0)},current);
            Check(catalog.Sizes.Length==2,"distinct valid resolutions");
            Check(catalog.Rates(new Vector2Int(1920,1080)).Length==2,"59.94 and 60 Hz retained separately");
            Check(catalog.Rates(new Vector2Int(1280,720)).Single().value==120,"refresh rates belong to their resolution");
            Check(new VideoModeCatalog(Array.Empty<Resolution>(),current).Sizes.Single()==new Vector2Int(1920,1080),"current monitor fallback");
            Check(catalog.ClosestSize(1366,768)==new Vector2Int(1280,720),"unsupported saved mode adapted");
            var keys=GamePreferences.VideoKeys;var present=keys.Select(PlayerPrefs.HasKey).ToArray();var values=keys.Select(k=>PlayerPrefs.GetInt(k)).ToArray();
            int sync=QualitySettings.vSyncCount,cap=Application.targetFrameRate;
            try
            {
                var ui=new MenuSettings();ui.Prepare();
                GamePreferences.VSync=false;GamePreferences.FrameLimit=90;
                Check(QualitySettings.vSyncCount==0 && Application.targetFrameRate==90,"FPS cap without V-Sync");
                ui.ReadPointer(MenuSettings.VideoRow(4).center,true,false);
                Check(GamePreferences.VSync && Application.targetFrameRate==-1,"mouse enables V-Sync and suspends cap");
                ui.ReadPointer(MenuSettings.VideoRow(3).center,true,false);
                Check(GamePreferences.FrameLimit==90,"disabled FPS row preserves chosen cap");
                ui.ReadPointer(MenuSettings.VideoRow(4).center,true,false);
                Check(!GamePreferences.VSync && Application.targetFrameRate==90,"mouse restores saved FPS cap");
                var fpsRow=MenuSettings.VideoRow(3);
                ui.ReadPointer(new Vector2(fpsRow.xMax-262,fpsRow.center.y),true,false);
                Check(GamePreferences.FrameLimit==60,"left visible arrow decreases FPS");
                ui.ReadPointer(new Vector2(fpsRow.xMax-18,fpsRow.center.y),true,false);
                Check(GamePreferences.FrameLimit==90,"right visible arrow increases FPS");
                GamePreferences.FrameLimit=0;Check(Application.targetFrameRate==-1,"unlimited FPS");
                GamePreferences.Fullscreen=false;double hz=GamePreferences.RefreshRate.value;
                GamePreferences.CycleRefresh(1);Check(GamePreferences.RefreshRate.value==hz,"windowed Hz stays controlled by desktop");
                GamePreferences.CycleResolution(1);
                Check(GamePreferences.Resolutions.Contains(GamePreferences.ResolutionSize),"resolution cycle uses supported monitor modes");
                Check(GamePreferences.RefreshRates.Any(r=>Math.Abs(r.value-GamePreferences.RefreshRate.value)<.001),"selected refresh rate supported");
                PlayerPrefs.Save();Check(PlayerPrefs.GetInt(keys[5])==0,"video preferences persisted");
            }
            finally
            {
                for(int i=0;i<keys.Length;i++){if(present[i])PlayerPrefs.SetInt(keys[i],values[i]);else PlayerPrefs.DeleteKey(keys[i]);}
                PlayerPrefs.Save();GamePreferences.RefreshVideoModes();QualitySettings.vSyncCount=sync;Application.targetFrameRate=cap;
            }
        }
    }
}
#endif
