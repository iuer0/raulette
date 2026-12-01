using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lacetania.Roulette
{
    internal sealed class MenuCredits : IDisposable
    {
        private static readonly (string Role, string Names)[] Lines =
        {
            ("", "Raulette"),
            ("EQUIPO", "Isaac · Bernat · Ayman · Cesar"),
            ("EQUIPO", "Manel · iuer0 · Aniol"),
            ("SUJETOS", "Guille y Raúl"),
            ("ESCENARIO", "Aula de profesores"),
            ("MÚSICA DE PARTIDA Y CIERRE", "Piano Black · Liquid Smooth (Lumatone Version)"),
            ("MÚSICA DE CRÉDITOS", "Dystopia · My Meds Aren’t Working")
        };
        private const float RollSeconds = 29f;
        private static readonly Rect Back = new Rect(-73, 296, 146, 40);
        private Texture2D background;
        private GUIStyle title, role, names;
        private float opacity, elapsed;

        public bool Showing { get; private set; }
        public bool Visible => opacity > 0;

        public void Open()
        {
            elapsed = 0;
            Showing = true;
        }

        public void Hide() => Showing = false;

        public bool Advance(float dt)
        {
            opacity = Mathf.MoveTowards(opacity, Showing ? 1f : 0f, dt / (Showing ? .78f : .40f));
            if (!Showing) return false;
            elapsed += dt;
            var mouse = Mouse.current;
            return elapsed >= RollSeconds + 3f || (mouse != null && mouse.leftButton.wasPressedThisFrame &&
                Back.Contains(MenuConnection.ScreenToCanvas(mouse.position.ReadValue())));
        }

        public void Draw(Rect screen)
        {
            if (background == null) CreateFilmBackground();
            if (title == null)
            {
                var ink = new Color(.94f, .92f, .87f);
                title = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 50, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = ink }
                };
                names = new GUIStyle(title) { fontSize = 25, fontStyle = FontStyle.Normal, wordWrap = true };
                role = new GUIStyle(title) { fontSize = 15, normal = { textColor = new Color(.68f, .65f, .60f) } };
            }
            var previous = GUI.color;
            GUI.color = new Color(1, 1, 1, opacity);
            float grainFrame = Mathf.Floor(Time.unscaledTime * 12f);
            GUI.DrawTextureWithTexCoords(screen, background,
                new Rect((grainFrame % 5 - 2) / background.width, (grainFrame % 3 - 1) / background.height, 1, 1));
            MenuArt.Folio("CLAUSTRO / CR?DITOS");
            GUI.Label(new Rect(-500,-225,1000,80),"RAULETTE",title);
            MenuArt.Fill(new Rect(-38,-132,76,2),MenuArt.Red);
            float pageDuration=RollSeconds/(Lines.Length-1);
            int page=Mathf.Min(Lines.Length-2,Mathf.FloorToInt(elapsed/pageDuration));
            float local=elapsed-page*pageDuration;
            float cardFade=Mathf.SmoothStep(0,1,local/.65f)*(1-Mathf.SmoothStep(0,1,(local-pageDuration+.65f)/.65f));
            float drift=Mathf.Lerp(13,0,Mathf.SmoothStep(0,1,local/1.2f));
            GUI.color=new Color(1,1,1,opacity*cardFade);
            var entry=Lines[page+1];
            if(elapsed<RollSeconds)
            {
                GUI.Label(new Rect(-470,-52+drift,940,30),entry.Role,role);
                GUI.Label(new Rect(-470,-10+drift,940,100),entry.Names,names);
            }
            else
            {
                GUI.color=new Color(1,1,1,opacity);
                GUI.Label(new Rect(-470,-50,940,90),"GRACIAS POR JUGAR",names);
            }
            GUI.color=new Color(1,1,1,opacity);
            for(int i=0;i<Lines.Length-1;i++)
                MenuArt.Fill(new Rect(-88+i*31,179,22,2),i==page?MenuArt.Paper:MenuArt.Rule);
            MenuArt.Fill(new Rect(-480,242,960,1),MenuArt.Rule);
            GUI.color = new Color(1, 1, 1, opacity * (Back.Contains(Event.current.mousePosition) ? .24f : .10f));
            GUI.DrawTexture(Back, Texture2D.whiteTexture);
            GUI.color = new Color(1, 1, 1, opacity);
            GUI.Label(Back, "VOLVER", role);
            GUI.color = previous;
        }

        private void CreateFilmBackground()
        {
            const int width = 320, height = 180;
            background = new Texture2D(width, height, TextureFormat.RGB24, false)
            {
                name = "Grano_de_pelicula", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[width * height];
            var random = new System.Random(1948);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float dx = x / (width - 1f) * 2 - 1;
                float dy = y / (height - 1f) * 2 - 1;
                float center = Mathf.Clamp01(1 - (dx * dx + dy * dy) * .66f);
                byte shade = (byte)(3 + center * 11f + random.NextDouble() * 8f);
                pixels[y * width + x] = new Color32(shade, shade, shade, 255);
            }
            background.SetPixels32(pixels);
            background.Apply(false, true);
        }

        public void Dispose()
        {
            if (background != null) UnityEngine.Object.Destroy(background);
        }
    }
}
