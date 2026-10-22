using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Lacetania.Roulette
{
    // Interfaz mínima: la mesa, el arma, los personajes y los objetos son los controles.
    public sealed class GameScreen : MonoBehaviour
    {
        public GameAudio audioManager;
        public TableView tableView;
        private MatchState state;
        private bool gate = true, aiming, stealing;
        private bool pendingGate, nextGate, showLoadSummary = true;
        private float captionUntil, interactionUntil;
        private string eventText = "", privateClue = "", hoverText = "";
        private GUIStyle large, medium, small, centered;
        private GUIStyle largeShadow, mediumShadow, smallShadow, centeredShadow;
        private GUIStyle victoryButton;
        private Texture2D buttonNormal, buttonHover, buttonPressed;
        private static readonly Color Ink = new Color(.91f, .87f, .73f);

        private void Start()
        {
            // Algunos modelos importados incluyen cámaras propias. Solo la cámara de la mesa
            // debe dibujar la partida; de otro modo una vista interna del modelo tapa la escena.
            foreach (var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (tableView != null && camera != tableView.tableCamera) camera.enabled = false;
            state = new MatchState(); state.StartMatch();
            eventText = state.message;
            SyncWorld();
            if (tableView != null) tableView.ShowLoadPreview(state);
            if (tableView != null) tableView.PresentReload();
            if (audioManager != null) audioManager.Play(audioManager.reload);
        }

        private void Update()
        {
            if (state == null) return;
            var key = Keyboard.current; var mouse = Mouse.current;
            if (key != null && key.escapeKey.wasPressedThisFrame)
            {
                if (aiming || stealing)
                {
                    aiming = stealing = false; eventText = "Acción cancelada.";
                    captionUntil = Time.time + 1.6f;
                    if (tableView != null) tableView.ReturnOverview();
                }
                else SceneManager.LoadScene("MainMenu");
                return;
            }
            if (pendingGate)
            {
                return;
            }
            if (Time.time < interactionUntil) return;
            if (gate || state.MatchOver || state.awaitingNextRound || state.awaitingReload)
            {
                if (state.MatchOver)
                {
                    if (key != null && key.rKey.wasPressedThisFrame) NewMatch();
                }
                else if (key != null && (key.spaceKey.wasPressedThisFrame || key.enterKey.wasPressedThisFrame) ||
                         mouse != null && mouse.leftButton.wasPressedThisFrame)
                    AdvanceGate();
                return;
            }
            WorldHotspot target = Hit(mouse);
            hoverText = Describe(target);
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && target != null) Click(target);
        }

        private WorldHotspot Hit(Mouse mouse)
        {
            if (mouse == null || tableView == null || tableView.tableCamera == null) return null;
            Ray ray = tableView.tableCamera.ScreenPointToRay(mouse.position.ReadValue());
            return Physics.Raycast(ray, out RaycastHit hit, 20f) ? hit.collider.GetComponentInParent<WorldHotspot>() : null;
        }

        private void Click(WorldHotspot target)
        {
            if (stealing)
            {
                if (target.role == WorldHotspot.Role.Item && target.owner == state.Other) Steal(target.index);
                else if (target.role == WorldHotspot.Role.Gun) { stealing = false; eventText = "Adrenalina cancelada."; captionUntil = Time.time + 1.6f; }
                return;
            }
            if (aiming)
            {
                if (target.role == WorldHotspot.Role.Body && target.owner == state.Other) Shoot(false);
                else if (target.role == WorldHotspot.Role.SelfTarget && target.owner == state.currentPlayer) Shoot(true);
                else if (target.role == WorldHotspot.Role.Gun)
                {
                    aiming = false; eventText = "Dejas el arma sobre la mesa.";
                    captionUntil = Time.time + 1.6f;
                    if (tableView != null) tableView.ReturnOverview();
                }
                return;
            }
            if (target.role == WorldHotspot.Role.Gun)
            {
                aiming = true; privateClue = ""; eventText = "Elige: rival o tu marca en la mesa.";
                captionUntil = Time.time + 2.5f;
                interactionUntil = Time.time + .46f;
                if (tableView != null) tableView.Aim(state.currentPlayer);
                if (audioManager != null) audioManager.Play(audioManager.click);
            }
            else if (target.role == WorldHotspot.Role.Item && target.owner == state.currentPlayer)
            {
                if (target.index >= state.players[state.currentPlayer].items.Count) return;
                if (state.players[state.currentPlayer].items[target.index] == ItemKind.Adrenalina)
                {
                    stealing = true; eventText = "ADRENALINA: pulsa un objeto del rival. Pulsa el arma para cancelar.";
                    captionUntil = Time.time + 3f;
                }
                else UseItem(target.index);
            }
        }

        private string Describe(WorldHotspot target)
        {
            if (target == null) return "";
            if (target.role == WorldHotspot.Role.Gun) return aiming || stealing ? "CANCELAR" : "COGER EL ARMA";
            if (target.role == WorldHotspot.Role.Body) return aiming && target.owner == state.Other ? "DISPARAR AL RIVAL" : "";
            if (target.role == WorldHotspot.Role.SelfTarget) return aiming && target.owner == state.currentPlayer ? "DISPARARTE" : "";
            if (target.role != WorldHotspot.Role.Item || target.index >= state.players[target.owner].items.Count) return "";
            ItemKind kind = state.players[target.owner].items[target.index];
            if (target.owner != state.currentPlayer && !stealing) return "OBJETO DEL RIVAL";
            return Hint(kind);
        }

        private void UseItem(int index)
        {
            ItemKind kind = state.players[state.currentPlayer].items[index];
            Vector3 point = tableView.itemSlots[state.currentPlayer * 8 + index].modelAnchor.position;
            int oldHealth = state.players[state.currentPlayer].health;
            if (!state.UseItem(state.currentPlayer, index))
            {
                eventText = "Ahora no puedes usar ese objeto."; captionUntil = Time.time + 1.8f; return;
            }
            ItemFeedback(kind, point, oldHealth != state.players[state.currentPlayer].health);
        }

        private void Steal(int index)
        {
            if (index >= state.players[state.Other].items.Count) return;
            ItemKind kind = state.players[state.Other].items[index];
            Vector3 point = tableView.itemSlots[state.Other * 8 + index].modelAnchor.position;
            int oldHealth = state.players[state.currentPlayer].health;
            if (!state.StealAndUse(index))
            {
                eventText = "No puedes robar ese objeto ahora."; captionUntil = Time.time + 1.8f; return;
            }
            stealing = false; ItemFeedback(kind, point, oldHealth != state.players[state.currentPlayer].health);
        }

        private void ItemFeedback(ItemKind kind, Vector3 point, bool healthChanged)
        {
            if (kind == ItemKind.Bebida) privateClue = "";
            if (kind == ItemKind.Lupa || kind == ItemKind.Telefono)
            {
                privateClue = state.message; eventText = "Información privada para el jugador activo.";
            }
            else { privateClue = ""; eventText = state.message; }
            hoverText = "";
            captionUntil = Time.time + 3.7f;
            interactionUntil = Time.time + 2.2f;
            if (audioManager != null) audioManager.Play(audioManager.item);
            if (tableView != null) tableView.FocusItem(point);
            StartCoroutine(ItemSequence(healthChanged));
        }

        private IEnumerator ItemSequence(bool healthChanged)
        {
            yield return new WaitForSeconds(1.15f);
            SyncWorld();
            if (healthChanged && tableView != null)
            {
                tableView.FocusHealth(state.currentPlayer);
                yield return new WaitForSeconds(.78f);
            }
            if (tableView != null) tableView.ReturnOverview();
            if (state.MatchOver || state.awaitingNextRound || state.awaitingReload) gate = true;
        }

        private void Shoot(bool atSelf)
        {
            int shooter = state.currentPlayer;
            if (!state.Shoot(atSelf)) return;
            bool live = state.lastDamage;
            string result = state.message;
            aiming = false; privateClue = ""; eventText = "El arma tiembla...";
            hoverText = "";
            captionUntil = Time.time + 2f;
            nextGate = state.currentPlayer != shooter || state.awaitingReload || state.awaitingNextRound || state.MatchOver;
            pendingGate = true;
            gate = false;
            showLoadSummary = false;
            if (tableView != null)
            {
                tableView.SetAmmo(state);
                tableView.Fire(shooter, state.lastTarget, live, state.players[state.lastTarget].health,
                    () =>
                    {
                        eventText = result;
                        captionUntil = Time.time + 3.2f;
                        if (audioManager != null) audioManager.Shoot(live, atSelf);
                        tableView.RefreshHealth(state);
                    },
                    () =>
                    {
                        pendingGate = false;
                        gate = nextGate;
                        if (nextGate) SyncWorld();
                    });
            }
            else
            {
                eventText = result;
                captionUntil = Time.time + 3.2f;
                if (audioManager != null) audioManager.Shoot(live, atSelf);
                pendingGate = false;
                gate = nextGate;
            }
        }

        private void SyncWorld()
        {
            if (tableView == null) return;
            tableView.SetSeat(state.currentPlayer);
            tableView.SetAmmo(state);
            tableView.RefreshHealth(state);
            tableView.RefreshItems(state);
        }

        private void AdvanceGate()
        {
            if (state.awaitingNextRound)
            {
                state.BeginRound(); eventText = state.message; privateClue = "";
                if (tableView != null) tableView.ResetFigures();
                SyncWorld();
                showLoadSummary = true;
                captionUntil = Time.time + 3f;
                if (tableView != null) tableView.ShowLoadPreview(state);
                if (tableView != null) tableView.PresentReload();
                if (audioManager != null) audioManager.Play(audioManager.reload);
            }
            else if (state.awaitingReload)
            {
                state.LoadMagazine(); eventText = state.message; privateClue = ""; SyncWorld();
                showLoadSummary = true;
                captionUntil = Time.time + 3f;
                if (tableView != null) tableView.ShowLoadPreview(state);
                if (tableView != null) tableView.PresentReload();
                if (audioManager != null) audioManager.Play(audioManager.reload);
            }
            else
            {
                gate = false; eventText = $"Jugador {state.currentPlayer + 1}: elige el arma o un objeto.";
                showLoadSummary = false;
                captionUntil = Time.time + 2.1f;
                if (tableView != null) tableView.HideLoadPreview();
                if (tableView != null) tableView.ReturnOverview();
                if (audioManager != null) audioManager.Play(audioManager.click);
            }
        }

        private void NewMatch()
        {
            state.StartMatch(); gate = true; aiming = stealing = false;
            showLoadSummary = true;
            if (tableView != null) tableView.ResetFigures();
            eventText = state.message; privateClue = ""; SyncWorld();
            captionUntil = Time.time + 3f;
            if (tableView != null) tableView.ShowLoadPreview(state);
            if (tableView != null) tableView.PresentReload();
            if (audioManager != null) audioManager.Play(audioManager.reload);
        }

        private void OnGUI()
        {
            if (state == null) return;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            Styles();
            if (state.MatchOver && !pendingGate)
            {
                VictoryMenu();
                return;
            }
            if (!pendingGate && (gate || state.MatchOver || state.awaitingNextRound || state.awaitingReload))
            {
                string heading = state.MatchOver ? $"GANA JUGADOR {state.winner + 1}" :
                                 state.awaitingNextRound ? "FIN DE RONDA" :
                                 state.awaitingReload ? "CARGADOR VACÍO" :
                                 $"TURNO DE JUGADOR {state.currentPlayer + 1}";
                Text(new Rect(245, 555, 790, 38), heading, medium, mediumShadow);
                string detail = showLoadSummary && !state.MatchOver
                    ? $"{state.liveLoaded} REALES  ·  {state.blankLoaded} DE FOGUEO"
                    : eventText;
                Text(new Rect(245, 594, 790, 54), detail, centered, centeredShadow);
                Text(new Rect(245, 657, 790, 28), state.MatchOver ? "R: REVANCHA     ·     ESC: MENÚ" : "CLIC PARA CONTINUAR", small, smallShadow);
                return;
            }
            string caption = Time.time < captionUntil
                ? (!string.IsNullOrEmpty(privateClue) ? privateClue : eventText) : "";
            bool showHint = !string.IsNullOrEmpty(hoverText) && hoverText != caption;
            if (string.IsNullOrEmpty(caption) && !showHint) return;
            bool choosing = aiming || stealing;
            float top = choosing ? 48f : (showHint && !string.IsNullOrEmpty(caption) ? 612f : 640f);
            if (!string.IsNullOrEmpty(caption))
                Text(new Rect(270, choosing ? top + 2 : (showHint ? 614 : 644), 740, 38), caption, centered, centeredShadow);
            if (showHint)
                Text(new Rect(270, choosing ? (string.IsNullOrEmpty(caption) ? top + 4 : top + 42)
                                              : (string.IsNullOrEmpty(caption) ? 645 : 653), 740, 30), hoverText, small, smallShadow);
        }

        private void Styles()
        {
            if (large != null) return;
            large = new GUIStyle(GUI.skin.label) { fontSize = 40, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, normal = { textColor = Ink } };
            medium = new GUIStyle(large) { fontSize = 22 };
            small = new GUIStyle(large) { fontSize = 16 };
            centered = new GUIStyle(large) { fontSize = 19, wordWrap = true };
            mediumShadow = new GUIStyle(medium); mediumShadow.normal.textColor = Color.black;
            largeShadow = new GUIStyle(large); largeShadow.normal.textColor = Color.black;
            smallShadow = new GUIStyle(small); smallShadow.normal.textColor = Color.black;
            centeredShadow = new GUIStyle(centered); centeredShadow.normal.textColor = Color.black;
            buttonNormal = Solid(new Color(.19f, .18f, .15f));
            buttonHover = Solid(new Color(.34f, .27f, .16f));
            buttonPressed = Solid(new Color(.46f, .32f, .13f));
            victoryButton = new GUIStyle(GUI.skin.button)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = buttonNormal, textColor = Ink },
                hover = { background = buttonHover, textColor = Color.white },
                active = { background = buttonPressed, textColor = Color.white }
            };
        }

        private void VictoryMenu()
        {
            Color previous = GUI.color;
            GUI.color = new Color(0, 0, 0, .78f);
            GUI.DrawTexture(new Rect(0, 0, 1280, 720), Texture2D.whiteTexture);
            GUI.color = new Color(.055f, .058f, .053f, .98f);
            GUI.DrawTexture(new Rect(342, 122, 596, 476), Texture2D.whiteTexture);
            GUI.color = new Color(.56f, .43f, .21f);
            GUI.DrawTexture(new Rect(342, 122, 596, 3), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(342, 595, 596, 3), Texture2D.whiteTexture);
            GUI.color = previous;

            Text(new Rect(390, 164, 500, 36), "PARTIDA TERMINADA", medium, mediumShadow);
            Text(new Rect(375, 219, 530, 70), $"GANA JUGADOR {state.winner + 1}", large, largeShadow);
            Text(new Rect(390, 308, 500, 32),
                $"RONDAS   J1 {state.players[0].roundWins}  ·  {state.players[1].roundWins} J2",
                centered, centeredShadow);

            if (GUI.Button(new Rect(430, 390, 420, 58), "NUEVA PARTIDA", victoryButton))
            {
                if (audioManager != null) audioManager.Play(audioManager.click);
                NewMatch();
            }
            if (GUI.Button(new Rect(430, 473, 420, 58), "VOLVER AL MENÚ", victoryButton))
            {
                if (audioManager != null) audioManager.Play(audioManager.click);
                SceneManager.LoadScene("MainMenu");
            }
        }

        private static Texture2D Solid(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private void OnDestroy()
        {
            if (buttonNormal != null) Destroy(buttonNormal);
            if (buttonHover != null) Destroy(buttonHover);
            if (buttonPressed != null) Destroy(buttonPressed);
        }

        private static void Text(Rect rect, string value, GUIStyle style, GUIStyle shadow)
        {
            const float offset = 2f;
            GUI.Label(new Rect(rect.x - offset, rect.y, rect.width, rect.height), value, shadow);
            GUI.Label(new Rect(rect.x + offset, rect.y, rect.width, rect.height), value, shadow);
            GUI.Label(new Rect(rect.x, rect.y - offset, rect.width, rect.height), value, shadow);
            GUI.Label(new Rect(rect.x, rect.y + offset, rect.width, rect.height), value, shadow);
            GUI.Label(rect, value, style);
        }

        private static string Hint(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.Adrenalina: return "ADRENALINA · roba y usa un objeto rival";
                case ItemKind.Bebida: return "BEBIDA · expulsa y revela la bala actual";
                case ItemKind.Esposas: return "ESPOSAS · el rival pierde un turno";
                case ItemKind.Lupa: return "LUPA · revela la bala actual";
                case ItemKind.Pildoras: return "PÍLDORAS · cura 2 o pierde 1 vida";
                case ItemKind.Telefono: return "TELÉFONO · revela una bala futura";
                default: return "CIGARRILLO · recupera 1 vida";
            }
        }
    }
}
