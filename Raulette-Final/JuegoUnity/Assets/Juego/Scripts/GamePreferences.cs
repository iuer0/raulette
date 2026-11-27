using UnityEngine;
using System;
using System.Linq;

namespace Lacetania.Roulette
{
    internal static class GamePreferences
    {
        private const string MusicKey = "UltimaBala_Musica";
        private const string EffectsKey = "UltimaBala_Efectos";
        private const string FullscreenKey = "UltimaBala_PantallaCompleta";
        internal static readonly string[] VideoKeys={FullscreenKey,"Raulette_Ancho","Raulette_Alto","Raulette_HzNum","Raulette_HzDen","Raulette_FPS","Raulette_VSync"};
        internal static readonly int[] FrameLimits={30,60,90,120,144,165,240,0};
        private static VideoModeCatalog modes;
        private static bool defaultSync=true,applied;
        private static Vector2Int lastSize;
        private static RefreshRate lastRate;
        private static FullScreenMode lastMode;
        private static float LegacyVolume => PlayerPrefs.GetFloat("UltimaBala_Volumen", 1f);

        public static float Music
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, LegacyVolume));
            set => PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
        }

        public static float Effects
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, LegacyVolume));
            set => PlayerPrefs.SetFloat(EffectsKey, Mathf.Clamp01(value));
        }

        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
            set
            {
                PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
                ApplyDisplay();
                PlayerPrefs.Save();
            }
        }

        public static void ApplyDisplay()
        {
            EnsureModes();ApplyFrameTiming();
            if(Application.isEditor)return;
            if(!PlayerPrefs.HasKey(FullscreenKey) && !PlayerPrefs.HasKey(VideoKeys[1]) && !PlayerPrefs.HasKey(VideoKeys[3]))return;
            var size=ResolutionSize;var rate=RefreshRate;
            var mode=Fullscreen?FullScreenMode.ExclusiveFullScreen:FullScreenMode.Windowed;
            if(!applied || size!=lastSize || rate.value!=lastRate.value || mode!=lastMode || Screen.fullScreenMode!=mode)
            {
                Screen.SetResolution(size.x,size.y,mode,rate);
                lastSize=size;lastRate=rate;lastMode=mode;applied=true;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset(){modes=null;applied=false;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnSceneLoaded()=>ApplyDisplay();
        private static void EnsureModes()
        {
            if(modes!=null)return;
            defaultSync=QualitySettings.vSyncCount>0;
            var current=Screen.currentResolution;
            if(current.width<=0 || current.height<=0){current.width=Mathf.Max(640,Screen.width);current.height=Mathf.Max(480,Screen.height);}
            if(current.refreshRateRatio.denominator==0 || current.refreshRateRatio.numerator==0)current.refreshRateRatio=new RefreshRate{numerator=60,denominator=1};
            modes=new VideoModeCatalog(Screen.resolutions,current);
        }
        internal static void RefreshVideoModes(){modes=null;applied=false;EnsureModes();}
        internal static Vector2Int[] Resolutions {get{EnsureModes();return modes.Sizes;}}
        internal static Vector2Int ResolutionSize
        {
            get{EnsureModes();var current=Screen.currentResolution;return modes.ClosestSize(PlayerPrefs.GetInt(VideoKeys[1],current.width),PlayerPrefs.GetInt(VideoKeys[2],current.height));}
        }
        internal static RefreshRate[] RefreshRates {get{EnsureModes();return modes.Rates(ResolutionSize);}}
        internal static RefreshRate RefreshRate
        {
            get
            {
                EnsureModes();double fallback=Screen.currentResolution.refreshRateRatio.value;
                int n=PlayerPrefs.GetInt(VideoKeys[3],0),d=PlayerPrefs.GetInt(VideoKeys[4],1);
                return modes.ClosestRate(ResolutionSize,n>0 && d>0?n/(double)d:fallback);
            }
        }
        internal static int FrameLimit
        {
            get {int value=PlayerPrefs.GetInt(VideoKeys[5],60);return FrameLimits.Contains(value)?value:60;}
            set{PlayerPrefs.SetInt(VideoKeys[5],FrameLimits.Contains(value)?value:60);ApplyFrameTiming();PlayerPrefs.Save();}
        }
        internal static bool VSync
        {
            get{EnsureModes();return PlayerPrefs.GetInt(VideoKeys[6],defaultSync?1:0)!=0;}
            set{PlayerPrefs.SetInt(VideoKeys[6],value?1:0);ApplyFrameTiming();PlayerPrefs.Save();}
        }
        internal static void ApplyFrameTiming()
        {
            QualitySettings.vSyncCount=VSync?1:0;
            Application.targetFrameRate=VSync || FrameLimit==0?-1:FrameLimit;
        }
        internal static void CycleResolution(int direction)
        {
            var sizes=Resolutions;int index=Array.IndexOf(sizes,ResolutionSize);
            double hz=RefreshRate.value;var size=sizes[(index+direction+sizes.Length)%sizes.Length];
            PlayerPrefs.SetInt(VideoKeys[1],size.x);PlayerPrefs.SetInt(VideoKeys[2],size.y);
            SaveRate(modes.ClosestRate(size,hz));ApplyDisplay();PlayerPrefs.Save();
        }
        internal static void CycleRefresh(int direction)
        {
            if(!Fullscreen)return;
            var rates=RefreshRates;double hz=RefreshRate.value;
            int index=Array.FindIndex(rates,r=>Math.Abs(r.value-hz)<.001);
            SaveRate(rates[(Mathf.Max(0,index)+direction+rates.Length)%rates.Length]);ApplyDisplay();PlayerPrefs.Save();
        }
        private static void SaveRate(RefreshRate rate)
        {PlayerPrefs.SetInt(VideoKeys[3],(int)rate.numerator);PlayerPrefs.SetInt(VideoKeys[4],(int)rate.denominator);}
    }
}
