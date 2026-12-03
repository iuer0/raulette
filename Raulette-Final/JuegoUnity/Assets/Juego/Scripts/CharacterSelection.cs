using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lacetania.Roulette
{
    internal sealed class CharacterSelection
    {
        private readonly CharacterRoster roster;
        public bool Visible { get; private set; }
        public int Player { get; private set; }
        public int Focused { get; private set; }
        public int FirstChoice { get; private set; } = -1;
        public Action Completed, Cancelled;
        private float readyAt;
        private GUIStyle title, subtitle, name, small, center, playerTitle, tileName;
        private static readonly Color Paper = new Color(.91f, .86f, .74f);
        private static readonly Color Muted = new Color(.53f, .55f, .51f);
        private static readonly Rect BackRect = new Rect(-520, 254, 170, 46);
        private static readonly Rect ConfirmRect = new Rect(175, 254, 345, 46);
        private Color Accent => Player == 0 ? new Color(.36f, .67f, .75f) : new Color(.79f, .48f, .27f);

        // PvP en red (Docs/PVP.md, paso 4): cada ordenador elige solo en su panel (J1 el host,
        // J2 el cliente) y ve en el otro lo que hace el rival. null en hotseat.
        private NetLink link;
        private int seenRejections;
        public bool Networked => link != null;
        public string NetMessage { get; private set; } = "";
        // Motivo por el que se cerró la selección en red sin completarse (null si no hubo error).
        public string LostReason { get; private set; }

        public CharacterSelection(CharacterRoster roster) => this.roster = roster;

        public void Open()
        {
            link = null;
            Visible = true;
            Player = 0;
            FirstChoice = -1;
            Focused = 0;
            readyAt = Time.unscaledTime + .22f;
        }

        // La conexión ya debe estar lista (link.Ready). Al completarse, CharacterSession tiene el
        // mismo par en los dos ordenadores y se llama a Completed.
        public void OpenNetwork(NetLink netLink)
        {
            link = netLink;
            Visible = true;
            Player = link.LocalSeat;
            FirstChoice = -1;
            Focused = -1;
            seenRejections = link.LocalChoiceRejections;
            NetMessage = "";
            LostReason = null;
            Step(1);
            readyAt = Time.unscaledTime + .22f;
        }

        // Hilo principal, cada fotograma mientras la selección en red está abierta (ReadInput ya
        // lo llama). Devuelve false si la selección se ha cerrado.
        internal bool PollNetwork()
        {
            if (!Visible || link == null) return Visible;
            link.Pump();
            if (link.Lost)
            {
                LostReason = link.LostReason;
                Visible = false;
                Cancelled?.Invoke();
                return false;
            }
            if (link.LocalChoiceRejections != seenRejections)
            {
                seenRejections = link.LocalChoiceRejections;
                int taken = IndexOf(link.RemoteChoice);
                NetMessage = (taken >= 0 ? roster.characters[taken].displayName.ToUpperInvariant() : "ESE PERSONAJE") +
                             $" YA ES DE J{link.RemoteSeat + 1}. ELIGE OTRO.";
                readyAt = Time.unscaledTime + .18f;
            }
            if (link.LocalChoice == null && !CanChoose(Focused)) Step(1);
            if (link.CharactersChosen)
            {
                Visible = false;
                if (CharacterSession.Choose(roster, link.ChoiceFor(0), link.ChoiceFor(1))) Completed?.Invoke();
                else
                {
                    LostReason = "El rival eligió un personaje que este ordenador no tiene.";
                    Cancelled?.Invoke();
                }
                return false;
            }
            return true;
        }

        private int IndexOf(string id) =>
            id == null || roster == null ? -1 : Array.FindIndex(roster.characters, entry => entry.id == id);

        // Personaje confirmado en cada panel (-1 si aún no hay).
        private int ConfirmedIndex(int seat) =>
            link != null ? IndexOf(link.ChoiceFor(seat)) : seat == 0 && Player == 1 ? FirstChoice : -1;

        private bool Choosing(int seat) => seat == Player && (link == null || link.LocalChoice == null);

        public void Back()
        {
            if (link != null)
            {
                // En red, volver atrás es salir de la partida; quien abrió la selección cierra la conexión.
                Visible = false;
                Cancelled?.Invoke();
                return;
            }
            if (Player == 1)
            {
                Player = 0;
                Focused = FirstChoice;
                FirstChoice = -1;
                readyAt = Time.unscaledTime + .18f;
            }
            else { Visible = false; Cancelled?.Invoke(); }
        }

        public bool CanChoose(int index) => roster != null && index >= 0 && index < roster.characters.Length &&
            (link != null
                ? link.LocalChoice == null && roster.characters[index].id != link.RemoteChoice
                : !(Player == 1 && index == FirstChoice));

        public void Select(int index)
        {
            if (CanChoose(index)) Focused = index;
        }

        public bool Confirm()
        {
            if (!Visible || Time.unscaledTime < readyAt || !CanChoose(Focused)) return false;
            if (link != null)
            {
                if (!link.ChooseCharacter(roster.characters[Focused].id)) return false;
                NetMessage = "ESPERANDO A QUE EL RIVAL ELIJA...";
                return true;
            }
            if (Player == 0)
            {
                FirstChoice = Focused;
                Player = 1;
                Step(1);
                readyAt = Time.unscaledTime + .24f;
            }
            else
            {
                if (!CharacterSession.Choose(roster, roster.characters[FirstChoice].id, roster.characters[Focused].id))
                    return false;
                Visible = false;
                Completed?.Invoke();
            }
            return true;
        }

        private void Step(int direction)
        {
            for (int i = 0; i < roster.characters.Length; i++)
            {
                Focused = (Focused + direction + roster.characters.Length) % roster.characters.Length;
                if (CanChoose(Focused)) return;
            }
        }

        public void ReadInput()
        {
            if (!Visible) return;
            if (link != null && !PollNetwork()) return;
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                (pad != null && pad.buttonEast.wasPressedThisFrame)) { Back(); return; }
            if (Time.unscaledTime < readyAt) return;
            if ((keyboard != null && (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)) ||
                (pad != null && pad.dpad.left.wasPressedThisFrame)) Step(-1);
            if ((keyboard != null && (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)) ||
                (pad != null && pad.dpad.right.wasPressedThisFrame)) Step(1);
            if ((keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)) ||
                (pad != null && pad.buttonSouth.wasPressedThisFrame)) { Confirm(); return; }
            var mouse = Mouse.current;
            if (mouse != null)
                ReadPointer(MenuConnection.ScreenToCanvas(mouse.position.ReadValue()), mouse.leftButton.wasPressedThisFrame);
        }

        internal void ReadPointer(Vector2 point, bool pressed)
        {
            if (!Visible || Time.unscaledTime < readyAt) return;
            if (pressed && BackRect.Contains(point)) { Back(); return; }
            if (pressed && ConfirmRect.Contains(point)) { Confirm(); return; }
            for (int i = 0; i < roster.characters.Length; i++)
                if (pressed && CardRect(i).Contains(point)) Select(i);
        }

        internal Rect CardRect(int index)
        {
            return PanelCardRect(Player, index);
        }

        private static Rect PanelCardRect(int player, int index)
        {
            float left = player == 0 ? -272 : 42;
            return new Rect(left + index % 2 * 122, -146 + index / 2 * 119, 110, 109);
        }

        public void Draw(Rect screen)
        {
            if (!Visible) return;
            if (title == null)
            {
                title = Style(27, Paper, TextAnchor.MiddleCenter);
                subtitle = Style(17, Muted);
                name = Style(23, Paper, TextAnchor.MiddleCenter);
                small = Style(13, Muted);
                center = Style(15, Paper, TextAnchor.MiddleCenter);
                playerTitle = Style(24, Paper);
                tileName = Style(12, Paper, TextAnchor.MiddleCenter);
            }
            MenuArt.Surface(screen);
            MenuArt.Folio("EXPEDIENTES / SELECCIÓN");
            Fill(new Rect(-1, -282, 2, 460), new Color(.17f, .20f, .19f));
            DrawPanel(0);
            DrawPanel(1);
            Fill(new Rect(-520, 239, 1040, 1), new Color(.20f, .22f, .20f));
            GUI.Label(BackRect, "‹ ATRÁS", subtitle);
            Fill(ConfirmRect, new Color(.09f, .12f, .115f));
            Frame(ConfirmRect, Accent * .65f, 1);
            GUI.Label(ConfirmRect, link != null ? (link.LocalChoice != null ? "ESPERANDO..." : "CONFIRMAR") :
                Player == 0 ? "CONFIRMAR" : "JUGAR", center);
            GUI.Label(new Rect(-520, 319, 1040, 23),
                link != null && !string.IsNullOrEmpty(NetMessage) ? NetMessage : "← →    ENTER", small);
        }

        private void DrawPanel(int player)
        {
            bool active = Choosing(player);
            int confirmedIndex = ConfirmedIndex(player);
            bool confirmed = confirmedIndex >= 0;
            bool waiting = !active && !confirmed;
            int taken = ConfirmedIndex(1 - player);
            Color accent = player == 0 ? new Color(.36f, .67f, .75f) : new Color(.79f, .48f, .27f);
            float left = player == 0 ? -560 : 20;
            var panel = new Rect(left, -282, 540, 460);
            Fill(panel, new Color(.031f, .039f, .038f));
            Fill(new Rect(left, -282, 540, 2), active || confirmed ? accent : new Color(.13f, .16f, .15f));
            GUI.Label(new Rect(left + 20, -271, 280, 36), "J" + (player + 1), playerTitle);
            TintedLabel(new Rect(left + 319, -265, 200, 28),
                confirmed ? "LISTO" : active ? "ELIGE" : link != null && player != Player ? "ELIGIENDO..." : "",
                center, active || confirmed ? accent : Muted);
            Fill(new Rect(left + 20, -223, 500, 1), new Color(.15f, .18f, .17f));

            int preview = confirmed ? confirmedIndex : active ? Focused : -1;
            float portraitX = player == 0 ? -552 : 292;
            var portrait = new Rect(portraitX, -207, 260, 329);
            if (preview >= 0)
            {
                var character = roster.characters[preview];
                if (character.portrait != null)
                    GUI.DrawTexture(portrait, character.portrait, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(portraitX, 130, 260, 37), character.displayName.ToUpperInvariant(), name);
                Fill(new Rect(portraitX + 74, 170, 112, 2), accent);
            }
            else
            {
                Frame(new Rect(portraitX + 15, -194, 230, 295), new Color(.09f, .12f, .11f), 1);
                GUI.Label(new Rect(portraitX + 15, -75, 230, 60), "—", center);
            }

            float gridX = player == 0 ? -272 : 42;
            Fill(new Rect(gridX, -160, 232, 1), new Color(.15f, .18f, .17f));
            for (int i = 0; i < roster.characters.Length; i++)
            {
                var card = PanelCardRect(player, i);
                bool occupied = active && i == taken;
                bool selected = preview == i;
                Fill(card, new Color(.055f, .066f, .062f));
                if (roster.characters[i].portrait != null)
                    GUI.DrawTexture(new Rect(card.x + 3, card.y + 3, card.width - 6, 79),
                        roster.characters[i].portrait, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(card.x + 2, card.y + 82, card.width - 4, 24),
                    roster.characters[i].displayName.ToUpperInvariant(), tileName);
                if (waiting || occupied || confirmed && !selected)
                    Fill(card, new Color(0, 0, 0, occupied ? .72f : .45f));
                if (selected)
                {
                    Frame(new Rect(card.x - 3, card.y - 3, card.width + 6, card.height + 6), accent * .22f, 2);
                    Frame(card, accent, 1);
                }
                if (occupied)
                {
                    Fill(new Rect(card.x + 6, card.y + 27, card.width - 12, 29), new Color(.03f, .045f, .044f));
                    GUI.Label(new Rect(card.x + 6, card.y + 27, card.width - 12, 29), "J" + (2 - player), tileName);
                }
                else if (confirmed && selected)
                {
                    Fill(new Rect(card.x + 4, card.y + 4, 27, 23), accent * .65f);
                    GUI.Label(new Rect(card.x + 4, card.y + 4, 27, 23), "J" + (player + 1), tileName);
                }
            }
        }

        private static void TintedLabel(Rect rect, string text, GUIStyle style, Color tint)
        {
            var previous = GUI.color;
            GUI.color = tint;
            GUI.Label(rect, text, style);
            GUI.color = previous;
        }

        private static GUIStyle Style(int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft) =>
            new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, normal = { textColor = color } };
        private static void Frame(Rect rect, Color color, float width)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, width), color);
            Fill(new Rect(rect.x, rect.yMax - width, rect.width, width), color);
            Fill(new Rect(rect.x, rect.y, width, rect.height), color);
            Fill(new Rect(rect.xMax - width, rect.y, width, rect.height), color);
        }
        private static void Fill(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
