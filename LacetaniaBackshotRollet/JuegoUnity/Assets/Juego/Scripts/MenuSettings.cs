using UnityEngine;
using UnityEngine.InputSystem;
using System;

namespace Lacetania.Roulette
{
    internal sealed class MenuSettings
    {
        private static readonly Rect VideoTab = new Rect(-520, -132, 190, 42);
        private static readonly Rect SoundTab = new Rect(-520, -86, 190, 42);
        private static readonly Rect Music = new Rect(-292, -132, 812, 54);
        private static readonly Rect Effects = new Rect(-292, -74, 812, 54);
        private static readonly Rect Display = Music;
        private static readonly string[] VideoLabels={"Modo de pantalla","Resolución","Frecuencia","Límite de FPS","V-Sync"};
        internal static Rect VideoRow(int index)=>new Rect(-292,-132+index*58,812,54);
        private static readonly Rect Back = new Rect(-520, 240, 162, 44);
        private static readonly Color Slate = new Color(.026f, .031f, .032f);
        private static readonly Color Panel = new Color(.043f, .049f, .049f);
        private static readonly Color Selected = new Color(.086f, .090f, .083f);
        private static readonly Color Paper = new Color(.91f, .86f, .74f);
        private static readonly Color Ink = new Color(.64f, .61f, .53f);
        private static readonly Color Stamp = new Color(.67f, .34f, .27f);
        private static readonly Color Rule = new Color(.22f, .22f, .19f);
        private bool sound;
        private int selection, drag = -1;
        private GUIStyle title, label, right, folio,info,videoValue;
        public void Prepare(){CancelDrag();GamePreferences.RefreshVideoModes();}

        public bool ReadInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.tabKey.wasPressedThisFrame) SelectTab(!sound);
                if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame) selection=Mathf.Max(0,selection-1);
                if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame) selection=Mathf.Min(sound?1:4,selection+1);
                int step = 0;
                if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame) step--;
                if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) step++;
                if (sound && step != 0) SetVolume(selection, Volume(selection) + step * .05f);
                if (!sound && (step != 0 || keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                    ChangeVideo(selection,step==0?1:step);
            }

            var mouse = Mouse.current;
            if (mouse == null) return false;
            Vector2 point = MenuConnection.ScreenToCanvas(mouse.position.ReadValue());
            return ReadPointer(point, mouse.leftButton.wasPressedThisFrame, mouse.leftButton.isPressed);
        }

        internal bool ReadPointer(Vector2 point, bool pressed, bool held)
        {
            if (pressed)
            {
                if (Back.Contains(point)) return true;
                if (VideoTab.Contains(point)) SelectTab(false);
                else if (SoundTab.Contains(point)) SelectTab(true);
                else if (!sound)
                {
                    for(int i=0;i<5;i++)if(VideoRow(i).Contains(point))
                    {selection=i;ChangeVideo(i,point.x<VideoRow(i).xMax-140?-1:1);break;}
                }
                else if (sound && Music.Contains(point)) SelectSlider(Music, 0, point.x);
                else if (sound && Effects.Contains(point)) SelectSlider(Effects, 1, point.x);
            }
            if (!held) drag = -1;
            if (drag >= 0)
            {
                Rect track = Track(drag == 0 ? Music : Effects);
                SetVolume(drag, Mathf.InverseLerp(track.xMin, track.xMax, point.x));
            }
            return false;
        }

        public void CancelDrag() => drag = -1;
        private static void ChangeVideo(int row,int direction)
        {
            switch(row)
            {
                case 0:GamePreferences.Fullscreen=!GamePreferences.Fullscreen;break;
                case 1:GamePreferences.CycleResolution(direction);break;
                case 2:GamePreferences.CycleRefresh(direction);break;
                case 3:
                    if(GamePreferences.VSync)return;
                    var options=GamePreferences.FrameLimits;int index=Array.IndexOf(options,GamePreferences.FrameLimit);
                    GamePreferences.FrameLimit=options[(index+direction+options.Length)%options.Length];break;
                case 4:GamePreferences.VSync=!GamePreferences.VSync;break;
            }
        }

        private void SelectSlider(Rect row, int index, float x)
        {
            selection = index;
            Rect track = Track(row);
            if (x >= track.xMin - 8 && x <= track.xMax + 8) drag = index;
        }

        private void SelectTab(bool showSound)
        {
            sound = showSound;
            selection = 0;
            CancelDrag();
        }

        public void Draw(Rect screen)
        {
            if (title == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 21, alignment = TextAnchor.MiddleLeft, normal = { textColor = Paper } };
                title = new GUIStyle(label) { fontSize = 37, fontStyle = FontStyle.Bold };
                right = new GUIStyle(label) { alignment = TextAnchor.MiddleRight };
                videoValue=new GUIStyle(label){alignment=TextAnchor.MiddleCenter};
                folio = new GUIStyle(right) { fontSize = 14, normal = { textColor = Ink } };
                info=new GUIStyle(folio){alignment=TextAnchor.MiddleLeft,fontSize=13};
            }
            MenuArt.Surface(screen);
            Fill(new Rect(-548, -269, 1096, 570), Panel);
            Fill(new Rect(-548, -269, 1096, 1), Rule);
            Fill(new Rect(-548, 300, 1096, 1), Rule);
            Fill(new Rect(-520, -250, 27, 2), Stamp);
            GUI.Label(new Rect(-523, -244, 700, 64), "Ajustes", title);
            GUI.Label(new Rect(235, -230, 285, 37), "RAULETTE   /   AULA 11:29", folio);
            Fill(new Rect(-520, -164, 1040, 1), Rule);
            Fill(new Rect(-310, -132, 1, 286), Rule);
            DrawTab(VideoTab, "Vídeo", !sound);
            DrawTab(SoundTab, "Sonido", sound);
            if (sound)
            {
                DrawSlider(Music, 0, "Volumen de música");
                DrawSlider(Effects, 1, "Volumen de efectos");
            }
            else
            {
                for(int i=0;i<5;i++)
                {
                    var row=VideoRow(i);bool enabled=i!=2 || GamePreferences.Fullscreen;
                    enabled &= i!=3 || !GamePreferences.VSync;
                    DrawRow(row,selection==i);
                    Color previous=GUI.color;if(!enabled)GUI.color=previous*new Color(.58f,.58f,.58f,1);
                    GUI.Label(new Rect(row.x+14,row.y,335,row.height),VideoLabels[i],label);
                    string value=VideoValue(i);
                    GUI.Label(new Rect(row.xMax-242,row.y,206,row.height),value,videoValue);
                    if(enabled)
                    {
                        GUI.Label(new Rect(row.xMax-274,row.y,24,row.height),"‹",right);
                        GUI.Label(new Rect(row.xMax-30,row.y,24,row.height),"›",right);
                    }
                    GUI.color=previous;
                }
                GUI.Label(new Rect(-292,171,812,38),GamePreferences.Fullscreen?
                    "Con V-Sync, la frecuencia del monitor controla los FPS.":"La frecuencia se aplica en pantalla completa.",info);
            }
            Fill(new Rect(-520, 226, 1040, 1), Rule);
            DrawTab(Back, "‹  Volver", false);
        }
        private static string VideoValue(int index)
        {
            switch(index)
            {
                case 0:return GamePreferences.Fullscreen?"Pantalla completa":"Ventana";
                case 1:var size=GamePreferences.ResolutionSize;return $"{size.x} × {size.y}";
                case 2:return $"{GamePreferences.RefreshRate.value:0.##} Hz";
                case 3:return GamePreferences.VSync?"Automático (V-Sync)":GamePreferences.FrameLimit==0?"Sin límite":GamePreferences.FrameLimit+" FPS";
                default:return GamePreferences.VSync?"Activado":"Desactivado";
            }
        }

        private void DrawTab(Rect row, string name, bool active)
        {
            if (active || row.Contains(Event.current.mousePosition)) Fill(row, Selected);
            if (active) Fill(new Rect(row.x, row.y + 7, 2, row.height - 14), Stamp);
            GUI.Label(new Rect(row.x + 12, row.y, row.width - 12, row.height), name, label);
        }

        private static void DrawRow(Rect row, bool selected)
        {
            if (selected || row.Contains(Event.current.mousePosition)) Fill(row, Selected);
            Fill(new Rect(row.x, row.yMax - 1, row.width, 1), Rule);
        }

        private void DrawSlider(Rect row, int index, string name)
        {
            float volume = Volume(index);
            DrawRow(row, selection == index);
            GUI.Label(new Rect(row.x + 14, row.y, 350, row.height), name, label);
            GUI.Label(new Rect(row.xMax - 92, row.y, 78, row.height), $"{Mathf.RoundToInt(volume * 100)} %", right);
            Rect track = Track(row);
            Fill(track, Rule);
            Fill(new Rect(track.x, track.y, track.width * volume, track.height), Ink);
            Fill(new Rect(track.x + track.width * volume - 5, track.y - 5, 10, track.height + 10), Paper);
        }

        private static Rect Track(Rect row) => new Rect(row.xMax - 325, row.center.y - 2, 225, 4);
        private static float Volume(int index) => index == 0 ? GamePreferences.Music : GamePreferences.Effects;

        private static void SetVolume(int index, float value)
        {
            if (index == 0) GamePreferences.Music = value;
            else GamePreferences.Effects = value;
        }

        private static void Fill(Rect area, Color color)
        {
            var previous = GUI.color;
            GUI.color = previous * color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
