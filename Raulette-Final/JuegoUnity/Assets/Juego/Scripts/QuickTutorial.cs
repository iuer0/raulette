using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lacetania.Roulette
{
    internal sealed class QuickTutorial
    {
        private static bool seen;
        public bool Visible { get; private set; }
        internal int Page { get; private set; }
        private Action completed;
        private float readyAt;
        private GUIStyle title, body, label;
        private static readonly Rect Next = new Rect(225, 205, 245, 52);
        private static readonly Rect Skip = new Rect(-470, 205, 160, 52);
        private static readonly Color Ink = new Color(.91f, .86f, .74f);
        private static readonly string[] Titles = { "APUNTA Y DECIDE", "REAL O FOGUEO", "VIDAS Y OBJETOS" };
        private static readonly string[] Texts = {
            "Pulsa el arma. Elige al rival o baja el ratón para apuntarte a ti.\nOtro clic sobre el personaje dispara. Puedes cambiar de objetivo.",
            "La carga muestra cuántas balas hay de cada tipo; el orden es secreto.\nLa real quita vida. Un fogueo contra ti te permite repetir turno.",
            "Las luces de la mesa son tus vidas. Gana dos rondas para vencer.\nDesde la segunda ronda, pulsa tus objetos para usarlos."
        };
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => seen = false;
        public void Open(Action onComplete)
        {
            if (seen) { onComplete(); return; }
            Page = 0; completed = onComplete; Visible = true;
            readyAt = Time.unscaledTime + .25f;
        }
        public void ReadInput()
        {
            var mouse = Mouse.current;
            if (Visible && mouse != null && mouse.leftButton.wasPressedThisFrame)
                ReadPointer(MenuConnection.ScreenToCanvas(mouse.position.ReadValue()));
        }
        internal void ReadPointer(Vector2 point)
        {
            if (!Visible || Time.unscaledTime < readyAt) return;
            if (Skip.Contains(point)) { Finish(); return; }
            if (!Next.Contains(point)) return;
            if (++Page >= Titles.Length) { Finish(); return; }
            readyAt = Time.unscaledTime + .2f;
        }
        private void Finish()
        {
            Visible = false; seen = true;
            var action = completed; completed = null; action?.Invoke();
        }
        public void Draw(Rect screen)
        {
            if (!Visible) return;
            title ??= Style(29);
            body ??= Style(20);
            label ??= Style(16);
            MenuArt.Surface(screen);
            MenuArt.Folio("NORMAS DEL CENTRO / GUÍA RÁPIDA");
            GUI.Label(new Rect(-470,-285,940,35), $"CÓMO JUGAR   ·   {Page + 1}/3", label);
            Fill(new Rect(-470,-235,940,1), new Color(.23f,.27f,.25f));
            GUI.Label(new Rect(-470,-192,940,55), Titles[Page], title);
            // A short visual sequence reinforces each rule without another paragraph.
            string[] icons = Page == 0 ? new[] { "ARMA", "OBJETIVO", "CLIC" } :
                Page == 1 ? new[] { "REAL", "?", "FOGUEO" } : new[] { "● ● ●", "OBJETOS", "2 RONDAS" };
            for (int i=0;i<3;i++)
            {
                var box = new Rect(-420 + i*290,-100,260,100);
                Fill(box,new Color(.045f,.062f,.059f));
                Fill(new Rect(box.x,box.y,box.width,2),i==0 ? new Color(.70f,.40f,.25f) : new Color(.28f,.55f,.61f));
                GUI.Label(box,icons[i],title);
            }
            GUI.Label(new Rect(-490,35,980,115),Texts[Page],body);
            GUI.Label(Skip,"SALTAR",label);
            Fill(Next,new Color(.08f,.13f,.12f));
            GUI.Label(Next,Page==2 ? "EMPEZAR" : "SIGUIENTE  ›",label);
        }
        private static GUIStyle Style(int size) => new GUIStyle(GUI.skin.label)
        { fontSize=size, alignment=TextAnchor.MiddleCenter, wordWrap=true, normal={textColor=Ink} };
        private static void Fill(Rect rect, Color color)
        {
            var previous=GUI.color; GUI.color=color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=previous;
        }
    }
}
