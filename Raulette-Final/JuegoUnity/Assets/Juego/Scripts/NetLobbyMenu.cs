using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lacetania.Roulette
{
    // Pantalla «PARTIDA EN RED» (Docs/PVP.md, paso 5): crear partida (muestra la IP de este
    // ordenador) o unirse por IP. Es una capa OnGUI sobre el menú, sin tocar la escena, con el
    // mismo papel que la selección de personajes. Cuando la conexión está lista (rival y
    // semilla), entrega el NetLink con Connected y se cierra; MenuConnection abre entonces la
    // selección de personajes en red.
    internal sealed class NetLobbyMenu
    {
        internal enum Page { Home, Hosting, Join, Connecting }

        // Motivo por el que terminó la última partida en red; el menú abre esta pantalla con él.
        internal static string NoticeOnReturn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetNotice() => NoticeOnReturn = null;
        private const string LastHostKey = "Raulette.Red.UltimaIP";

        public bool Visible { get; private set; }
        public Action<NetLink> Connected;
        public Action Closed;
        internal Page Current { get; private set; }
        internal string Address { get; set; } = "";
        internal string Message { get; private set; } = "";
        internal NetLink Link => link;

        private NetLink link;
        private string[] localAddresses = Array.Empty<string>();
        private float readyAt;
        private bool focusField;
        private GUIStyle title, subtitle, button, small, body, big, field;

        private static readonly Rect BackRect = new Rect(-520, 254, 170, 46);
        internal static readonly Rect HostRect = new Rect(-548, -118, 430, 58);
        internal static readonly Rect JoinRect = new Rect(-548, -44, 430, 58);
        internal static readonly Rect FieldRect = new Rect(-548, -70, 430, 52);
        internal static readonly Rect ConnectRect = new Rect(-548, 0, 430, 58);
        private static readonly Color Paper = new Color(.91f, .86f, .74f);
        private static readonly Color Muted = new Color(.53f, .55f, .51f);

        public void Open(string notice = null)
        {
            Visible = true;
            Current = Page.Home;
            Message = notice ?? "";
            readyAt = Time.unscaledTime + .2f;
        }

        // Vuelve al menú principal y cierra lo que estuviera a medio conectar.
        public void Close()
        {
            DropLink();
            Visible = false;
            Closed?.Invoke();
        }

        internal void StartHost()
        {
            DropLink();
            Application.runInBackground = true;
            link = NetLink.Host();
            NetLink.Current = link;
            localAddresses = NetSession.LocalAddresses();
            Current = Page.Hosting;
            Message = "";
        }

        internal void OpenJoin()
        {
            Current = Page.Join;
            if (string.IsNullOrEmpty(Address)) Address = PlayerPrefs.GetString(LastHostKey, "");
            Message = "";
            focusField = true;
            readyAt = Time.unscaledTime + .15f;
        }

        internal void StartJoin()
        {
            if (!NetSession.TryParseAddress(Address, out string host, out int port))
            {
                Message = "ESCRIBE UNA IP VÁLIDA, POR EJEMPLO 192.168.1.20";
                return;
            }
            PlayerPrefs.SetString(LastHostKey, Address.Trim());
            DropLink();
            Application.runInBackground = true;
            link = NetLink.Join(host, port);
            NetLink.Current = link;
            Current = Page.Connecting;
            Message = "";
        }

        // Escape o «ATRÁS»: un paso hacia atrás en cada pantalla.
        internal void Back()
        {
            if (Current == Page.Home) { Close(); return; }
            DropLink();
            Current = Current == Page.Connecting ? Page.Join : Page.Home;
            Message = "";
            readyAt = Time.unscaledTime + .15f;
        }

        private void DropLink()
        {
            link?.Dispose();
            link = null;
        }

        // Hilo principal, cada fotograma mientras está abierto.
        public void Update()
        {
            if (!Visible) return;
            if (link != null)
            {
                link.Pump();
                if (link.Lost)
                {
                    Message = link.LostReason.ToUpperInvariant();
                    DropLink();
                    Current = Current == Page.Connecting ? Page.Join : Page.Home;
                }
                else if (link.Ready)
                {
                    var ready = link;
                    link = null;          // Ya no es nuestro: lo cierra quien lo recibe.
                    Visible = false;
                    Connected?.Invoke(ready);
                    return;
                }
            }
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) { Back(); return; }
            if (Time.unscaledTime < readyAt) return;
            if (Current == Page.Join && keyboard != null &&
                (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) { StartJoin(); return; }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                ReadPointer(MenuConnection.ScreenToCanvas(mouse.position.ReadValue()));
        }

        internal void ReadPointer(Vector2 point)
        {
            if (!Visible || Time.unscaledTime < readyAt) return;
            if (BackRect.Contains(point)) { Back(); return; }
            switch (Current)
            {
                case Page.Home:
                    if (HostRect.Contains(point)) StartHost();
                    else if (JoinRect.Contains(point)) OpenJoin();
                    break;
                case Page.Join:
                    if (ConnectRect.Contains(point)) StartJoin();
                    break;
            }
        }

        public void Draw(Rect screen)
        {
            if (!Visible) return;
            Styles();
            MenuArt.Surface(screen);
            MenuArt.Folio("PARTIDA EN RED / MISMA RED LOCAL");
            GUI.Label(new Rect(-548, -262, 900, 60), "PARTIDA EN RED", title);
            GUI.Label(new Rect(-548, -206, 900, 30), "Cada profesor en su ordenador, conectados a la misma red.", subtitle);
            Vector2 pointer = Mouse.current != null ? MenuConnection.ScreenToCanvas(Mouse.current.position.ReadValue()) : new Vector2(-9999, -9999);
            switch (Current)
            {
                case Page.Home:
                    Button(HostRect, "CREAR PARTIDA", pointer);
                    GUI.Label(new Rect(-90, HostRect.y, 600, HostRect.height), "Tú esperas y el otro se une con tu IP.", body);
                    Button(JoinRect, "UNIRSE", pointer);
                    GUI.Label(new Rect(-90, JoinRect.y, 600, JoinRect.height), "Escribe la IP de quien ha creado la partida.", body);
                    break;
                case Page.Hosting:
                    GUI.Label(new Rect(-548, -130, 600, 26), "TU DIRECCIÓN", small);
                    string addresses = localAddresses.Length == 0 ? "SIN RED" : string.Join("   ·   ", localAddresses, 0, Math.Min(3, localAddresses.Length));
                    GUI.Label(new Rect(-548, -102, 1096, 56), addresses, big);
                    GUI.Label(new Rect(-548, -42, 600, 26), "PUERTO " + (link != null ? link.Session.Port : NetSession.DefaultPort), small);
                    GUI.Label(new Rect(-548, 20, 1000, 32), "Esperando al rival" + Dots(), body);
                    break;
                case Page.Join:
                    GUI.Label(new Rect(-548, -104, 600, 26), "IP DEL QUE HA CREADO LA PARTIDA", small);
                    MenuArt.Fill(FieldRect, new Color(.055f, .066f, .062f));
                    GUI.SetNextControlName("raulette-ip");
                    Address = GUI.TextField(new Rect(FieldRect.x + 14, FieldRect.y + 6, FieldRect.width - 28, FieldRect.height - 12), Address ?? "", 64, field);
                    if (focusField && Event.current.type == EventType.Repaint) { GUI.FocusControl("raulette-ip"); focusField = false; }
                    Button(ConnectRect, "CONECTAR", pointer);
                    break;
                case Page.Connecting:
                    GUI.Label(new Rect(-548, -70, 1000, 32), "Conectando con " + Address.Trim() + Dots(), body);
                    break;
            }
            if (!string.IsNullOrEmpty(Message))
            {
                MenuArt.Fill(new Rect(-548, 120, 4, 30), MenuArt.Red);
                GUI.Label(new Rect(-536, 120, 1080, 30), Message, small);
            }
            GUI.Label(BackRect, Current == Page.Hosting || Current == Page.Connecting ? "‹ CANCELAR" : "‹ ATRÁS", subtitle);
            GUI.Label(new Rect(-520, 319, 1040, 23), "ESC VUELVE ATRÁS", small);
        }

        private static string Dots() => new string('.', 1 + (int)(Time.unscaledTime * 2) % 3);

        private void Button(Rect rect, string text, Vector2 pointer)
        {
            bool hover = rect.Contains(pointer);
            MenuArt.Fill(rect, hover ? Paper : new Color(.09f, .12f, .115f));
            MenuArt.Fill(new Rect(rect.x, rect.y, 3, rect.height), MenuArt.Red);
            var previous = button.normal.textColor;
            button.normal.textColor = hover ? new Color(.07f, .06f, .05f) : Paper;
            GUI.Label(rect, text, button);
            button.normal.textColor = previous;
        }

        private void Styles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, normal = { textColor = Paper } };
            subtitle = new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.MiddleLeft, normal = { textColor = Muted } };
            body = new GUIStyle(subtitle) { fontSize = 18, normal = { textColor = Paper } };
            small = new GUIStyle(subtitle) { fontSize = 13 };
            big = new GUIStyle(title) { fontSize = 34, fontStyle = FontStyle.Normal };
            button = new GUIStyle(subtitle) { fontSize = 20, alignment = TextAnchor.MiddleCenter, normal = { textColor = Paper } };
            field = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 24, alignment = TextAnchor.MiddleLeft,
                normal = { textColor = Paper, background = null }, focused = { textColor = Paper, background = null },
                hover = { textColor = Paper, background = null }
            };
        }
    }
}
