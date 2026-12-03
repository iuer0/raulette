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
        private MatchFinale finale;
        private ClassroomEntrance entrance;
        internal bool EntranceRunning => entrance != null && entrance.Running;
        private bool gate = true, aiming, stealing;
        private bool pendingGate, nextGate, showLoadSummary = true;
        private bool awaitingItemRead;
        private int pendingTarget = -1;
        private float confirmAfter, lastCommentAt = -100f;
        private string lastComment = "";
        private const float LoadObservationSeconds = 3f;
        private const float ConfirmSettleSeconds = .75f;
        private const float AfterShotSeconds = 2.2f;
        private float captionUntil, interactionUntil;
        private string eventText = "", privateClue = "", hoverText = "";
        private GUIStyle large, medium, small, centered;
        private GUIStyle mediumShadow, smallShadow, centeredShadow;
        private GUIStyle choiceLetter, choiceCaption;
        private Texture2D choiceGlow;
        private WorldHotspot[] targetZones;
        private static readonly Rect RightChoice = new Rect(475,638,330,48);
        private static readonly Color Ink = new Color(.91f, .87f, .73f);

        // PvP en red (Docs/PVP.md, paso 3). net == null y localSeat == -1 en hotseat: todo
        // funciona como siempre. En red cada ordenador tiene su MatchState con la misma
        // semilla; solo el jugador en turno puede actuar, cada acción local se envía y las
        // del rival se aplican en orden cuando la presentación local está libre.
        private NetLink net;
        private int localSeat = -1;
        private bool replaying;
        private float lostAt = -1f;
        private string lostMessage = "";
        // Turno del jugador sentado en este ordenador (en hotseat, siempre).
        private bool Mine => localSeat < 0 || state.currentPlayer == localSeat;
        // Quien pulsa para seguir en una pantalla de carga o de fin de ronda: el que va a jugar.
        private int GateOwner => state.awaitingNextRound ? (state.round - 1) % 2 : state.currentPlayer;
        private bool MyGate => localSeat < 0 || GateOwner == localSeat;

        private void Start()
        {
            // Algunos modelos importados incluyen cámaras propias. Solo la cámara de la mesa
            // debe dibujar la partida; de otro modo una vista interna del modelo tapa la escena.
            foreach (var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (tableView != null && camera != tableView.tableCamera) camera.enabled = false;
            targetZones = FindObjectsByType<WorldHotspot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (NetLink.Current == null) NetLink.Current = NetLink.FromCommandLine(System.Environment.GetCommandLineArgs());
            net = NetLink.Current;
            // En red la partida sigue aunque la ventana pierda el foco: si no, quien espera deja
            // de ver las jugadas del rival (y no se pueden probar dos instancias en un ordenador).
            if (net != null) Application.runInBackground = true;
            if (net != null) StartCoroutine(WaitForRival());
            else BeginGame(new MatchState());
        }

        private IEnumerator WaitForRival()
        {
            // Update bombea la red; aquí solo se espera a tener rival y semilla.
            while (!net.Ready && !net.Lost) yield return null;
            if (net.Lost) yield break;
            localSeat = net.LocalSeat;
            BeginGame(new MatchState(net.Seed));
        }

        private void BeginGame(MatchState match)
        {
            state = match; state.StartMatch();
            SyncWorld();
            if (ClassroomEntrance.Consume()) StartCoroutine(EnterRoom());
            else PresentLoad();
        }

        private IEnumerator EnterRoom()
        {
            pendingGate=true;
            entrance=gameObject.AddComponent<ClassroomEntrance>();
            yield return entrance.Play(tableView);
            pendingGate=false;
            PresentLoad();
        }

        private void Update()
        {
            if (net != null && !PumpNetwork()) return;
            if (state == null || pendingGate) return;
            var key = Keyboard.current; var mouse = Mouse.current;
            if (finale != null)
            {
                finale.Update();
                if (key != null && key.rKey.wasPressedThisFrame)
                    NewMatch();
                return;
            }
            if (key != null && key.escapeKey.wasPressedThisFrame)
            {
                if (Mine && pendingTarget >= 0) ClearTarget();
                else if (Mine && (aiming || stealing)) CancelSelection();
                else LeaveToMenu();
                return;
            }
            if (Time.time < interactionUntil) return;
            bool advance = key != null && (key.spaceKey.wasPressedThisFrame || key.enterKey.wasPressedThisFrame);
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            if (gate || state.awaitingNextRound || state.awaitingReload)
            {
                if (advance || click) AdvanceFromInput();
                return;
            }
            // En red, cuando juega el rival solo se mira.
            if (!Mine) { hoverText = ""; return; }
            WorldHotspot target = Hit(mouse);
            hoverText = Describe(target);
            if(click && HandleConfirmationPointer(mouse.position.ReadValue())) return;
            if(click && target!=null)Click(target);
        }

        // ---------------- Red ----------------

        // Devuelve false si este fotograma no debe procesar nada más (conexión perdida).
        private bool PumpNetwork()
        {
            net.Pump();
            if (net.Lost)
            {
                if (lostAt < 0) OnNetworkLost(net.LostReason);
                else if (Time.unscaledTime > lostAt + 4f) LeaveToMenu(net.LostReason);
                return false;
            }
            if (state == null) return true;
            while (net.TryPeek(out string action) && ReadyForRemote(action))
            {
                net.TryTake(out action);
                ApplyRemote(action);
            }
            return true;
        }

        // Las acciones del rival esperan a que termine lo que se está mostrando aquí
        // (disparo, objeto, carga), igual que esperaron en su ordenador antes de enviarse.
        private bool ReadyForRemote(string action)
        {
            // Una revancha que llega con la partida nueva ya empezada (los dos la pidieron a la
            // vez) se descarta al momento; si no, bloquearía todo lo que venga detrás.
            if (action.StartsWith("REMATCH")) return finale != null || !state.MatchOver;
            return finale == null && !pendingGate && !awaitingItemRead && !EntranceRunning &&
                   Time.time >= interactionUntil && Time.time >= confirmAfter;
        }

        private bool RemoteTurn => state.currentPlayer != localSeat && !gate && !state.awaitingNextRound;

        private void ApplyRemote(string action)
        {
            string[] part = action.Split(' ');
            string expected = null;
            if (part.Length > 1 && part[part.Length - 1].StartsWith("#"))
            {
                expected = part[part.Length - 1].Substring(1);
                System.Array.Resize(ref part, part.Length - 1);
            }
            int value = -1;
            bool hasValue = part.Length == 2 && int.TryParse(part[1], out value);
            bool applied = false, staleRematch = false;
            replaying = true;
            try
            {
                switch (part[0])
                {
                    case "AIM":
                        if (applied = RemoteTurn && !aiming) TakeGun();
                        break;
                    case "TARGET":
                        if (applied = RemoteTurn && aiming && hasValue && (value == 0 || value == 1)) SelectTarget(value);
                        break;
                    case "CLEAR":
                        if (applied = RemoteTurn && pendingTarget >= 0) ClearTarget();
                        break;
                    case "CANCEL":
                        if (applied = RemoteTurn && (aiming || stealing)) CancelSelection();
                        break;
                    case "FIRE":
                        if (applied = RemoteTurn && hasValue && (value == 0 || value == 1) && state.CanAct) Shoot(value == 1);
                        break;
                    case "USE":
                        if (applied = RemoteTurn && hasValue && value >= 0 && value < state.players[state.currentPlayer].items.Count)
                            UseItem(value);
                        break;
                    case "ADVANCE":
                        if (applied = !MyGate && (gate || state.awaitingNextRound || state.awaitingReload)) AdvanceGate();
                        break;
                    case "REMATCH":
                        applied = true;
                        if (state.MatchOver) NewMatch();
                        else staleRematch = true;   // Los dos la pidieron a la vez: ya hay partida nueva.
                        break;
                }
            }
            finally { replaying = false; }
            // Con el mismo estado en los dos lados no debería pasar: indica desincronización.
            if (!applied) Debug.LogWarning("[PvP] Acción del rival ignorada: " + action + " | " + state.Fingerprint());
            // Una revancha descartada por llegar tarde no se compara: cada lado ya empezó la suya.
            if (expected != null && applied && !staleRematch && expected != state.ChecksumText())
            {
                Debug.LogWarning("[PvP] Desincronización tras " + action + ": aquí #" + state.ChecksumText() + " | " + state.Fingerprint());
                net.AbortDesync();
            }
        }

        // Envía al rival la acción que se acaba de hacer en este ordenador.
        private void Emit(string action)
        {
            if (net != null && !replaying) net.Send(action);
        }

        // Acciones que cambian la partida: van con la suma de control del estado resultante,
        // que el rival compara con la suya al aplicarlas (paso 6).
        private void EmitState(string action)
        {
            if (net != null && !replaying) net.Send(action + " #" + state.ChecksumText());
        }

        private void OnNetworkLost(string reason)
        {
            lostAt = Time.unscaledTime;
            lostMessage = "CONEXIÓN PERDIDA\n" + reason + "\nVolviendo al menú...";
            pendingGate = true;
            aiming = stealing = false;
        }

        // notice: motivo que verá el jugador en la pantalla de red al volver (null si salió él).
        private void LeaveToMenu(string notice = null)
        {
            if (notice != null) NetLobbyMenu.NoticeOnReturn = notice;
            if (net != null)
            {
                NetLink.EndCurrent();
                net = null;
            }
            SceneManager.LoadScene("MainMenu");
        }

        private void AdvanceFromInput()
        {
            if (MyGate) AdvanceGate();
        }

        private static Vector2 GuiPoint(Vector2 mouse)
        {
            return new Vector2(mouse.x*1280f/Screen.width,(Screen.height-mouse.y)*720f/Screen.height);
        }

        private bool HandleConfirmationKey(Key key)
        {
            // Shooting and changing target are pointer-only actions.
            return false;
        }

        private bool HandleConfirmationPointer(Vector2 mouse)
        {
            if(pendingTarget<0 || !aiming || pendingGate)return false;
            Vector2 point=GuiPoint(mouse);
            if(RightChoice.Contains(point)){ClearTarget();return true;}
            return false;
        }

        private void CancelSelection()
        {
            Emit("CANCEL");
            aiming = stealing = false;
            pendingTarget = -1;
            eventText = Mine ? "Dejas el arma sobre la mesa. Puedes reconsiderarlo." : "El rival deja el arma sobre la mesa.";
            captionUntil = Time.time + 3.2f;
            interactionUntil = Time.time + .9f;
            hoverText = "";
            if (tableView != null) tableView.ReturnOverview();
        }

        private void SelectTarget(int target)
        {
            Emit("TARGET " + target);
            pendingTarget = target;
            confirmAfter = Time.time + ConfirmSettleSeconds;
            captionUntil = float.PositiveInfinity;
            hoverText = "";
            if (tableView != null) tableView.PreviewTarget(state.currentPlayer,target);
            if (audioManager != null) audioManager.Play(audioManager.click);
        }

        private void ClearTarget()
        {
            if (pendingGate || pendingTarget < 0) return;
            Emit("CLEAR");
            pendingTarget = -1;
            eventText = Mine ? "Elige otro objetivo o deja el arma sobre la mesa." : "El rival cambia de objetivo.";
            captionUntil = float.PositiveInfinity;
            interactionUntil = Time.time + .45f;
            if (tableView != null) tableView.PreviewTarget(state.currentPlayer,state.Other);
        }

        private void ConfirmShot()
        {
            if (!aiming || pendingTarget < 0 || pendingGate || awaitingItemRead || gate ||
                Time.time < confirmAfter || Time.time < interactionUntil || !state.CanAct) return;
            Shoot(pendingTarget == state.currentPlayer);
        }

        private WorldHotspot Hit(Mouse mouse)
        {
            if (mouse == null || tableView == null || tableView.tableCamera == null) return null;
            return HitPosition(mouse.position.ReadValue());
        }

        internal WorldHotspot HitPosition(Vector2 position)
        {
            Ray ray = tableView.tableCamera.ScreenPointToRay(position);
            if (aiming)
            {
                // Follow the animated bones, including the side-on self-shot camera.
                // The old static chest box missed the head and identified our body as a rival.
                float nearest = float.PositiveInfinity;
                int owner = -1;
                for (int seat = 0; seat < 2; seat++)
                {
                    var actor = seat == 0 ? tableView.guille : tableView.raul;
                    if (actor == null || actor.head == null || !actor.gameObject.activeInHierarchy) continue;
                    Vector3 head = actor.head.position + actor.transform.up * .055f;
                    float distance = SphereDistance(ray, head, .155f);
                    Vector3 shoulders = actor.rightUpperArm != null && actor.leftUpperArm != null ?
                        (actor.rightUpperArm.position + actor.leftUpperArm.position) * .5f : head - Vector3.up * .22f;
                    for (int part = 0; part < 4; part++)
                        distance = Mathf.Min(distance, SphereDistance(ray, shoulders - actor.transform.up * (part * .085f), .18f));
                    if (distance < nearest) { nearest = distance; owner = seat; }
                }
                if (owner >= 0) return TargetZone(owner);
            }
            // The lower part of the view represents the player behind the camera.
            if (aiming && pendingTarget < 0 && state != null && position.x >= Screen.width * .18f &&
                position.x <= Screen.width * .82f && position.y >= 0 && position.y <= Screen.height * .28f)
                foreach (var zone in targetZones)
                    if (zone.role == WorldHotspot.Role.SelfTarget && zone.owner == state.currentPlayer)
                        return zone;
            var result = Physics.Raycast(ray, out RaycastHit hit, 20f) ? hit.collider.GetComponentInParent<WorldHotspot>() : null;
            if (aiming && result != null && (result.role == WorldHotspot.Role.Body || result.role == WorldHotspot.Role.SelfTarget))
                return TargetZone(result.owner);
            return result;
        }

        private WorldHotspot TargetZone(int owner)
        {
            var role = owner == state.currentPlayer ? WorldHotspot.Role.SelfTarget : WorldHotspot.Role.Body;
            foreach (var zone in targetZones)
                if (zone != null && zone.gameObject.activeInHierarchy && zone.owner == owner && zone.role == role) return zone;
            return null;
        }

        private static float SphereDistance(Ray ray, Vector3 center, float radius)
        {
            Vector3 offset = ray.origin - center;
            float b = Vector3.Dot(offset, ray.direction);
            float discriminant = b * b - (offset.sqrMagnitude - radius * radius);
            if (discriminant < 0) return float.PositiveInfinity;
            float distance = -b - Mathf.Sqrt(discriminant);
            return distance > .05f ? distance : float.PositiveInfinity;
        }

        private void Click(WorldHotspot target)
        {
            if (state == null || target == null || gate || pendingGate || awaitingItemRead ||
                Time.time < interactionUntil || !state.CanAct || !Mine) return;
            if (stealing)
            {
                if (target.role == WorldHotspot.Role.Item && target.owner == state.Other) Steal(target.index);
                else if (target.role == WorldHotspot.Role.Gun) { stealing = false; eventText = "Adrenalina cancelada."; captionUntil = Time.time + 1.6f; }
                return;
            }
            if (aiming)
            {
                bool valid = target.role == WorldHotspot.Role.Body && target.owner == state.Other ||
                             target.role == WorldHotspot.Role.SelfTarget && target.owner == state.currentPlayer;
                if (valid)
                {
                    if (pendingTarget == target.owner) ConfirmShot();
                    else SelectTarget(target.owner);
                }
                else if (target.role == WorldHotspot.Role.Gun) CancelSelection();
                return;
            }
            if (target.role == WorldHotspot.Role.Gun) TakeGun();
            else if (target.role == WorldHotspot.Role.Item && target.owner == state.currentPlayer)
            {
                if (target.index >= state.players[state.currentPlayer].items.Count) return;
                UseItem(target.index);
            }
        }

        private void TakeGun()
        {
            Emit("AIM");
            aiming = true; pendingTarget = -1; privateClue = "";
            eventText = Mine ? "Apunta al rival o baja el ratón para apuntarte a ti." : "El rival coge el arma.";
            captionUntil = float.PositiveInfinity;
            interactionUntil = Time.time + 1.8f;
            if (tableView != null) tableView.Aim(state.currentPlayer);
            if (audioManager != null) audioManager.Play(audioManager.click);
        }

        private string Describe(WorldHotspot target)
        {
            if (target == null) return "";
            if (target.role == WorldHotspot.Role.Gun) return aiming || stealing ? "CANCELAR" : "COGER EL ARMA";
            if (target.role == WorldHotspot.Role.Body) return aiming && target.owner == state.Other ? (pendingTarget == target.owner ? "VOLVER A PULSAR PARA CONFIRMAR" : "ELEGIR AL RIVAL") : "";
            if (target.role == WorldHotspot.Role.SelfTarget) return aiming && target.owner == state.currentPlayer ? (pendingTarget == target.owner ? "VOLVER A PULSAR PARA CONFIRMAR" : "ELEGIRTE A TI") : "";
            if (target.role != WorldHotspot.Role.Item || target.index >= state.players[target.owner].items.Count) return "";
            ItemKind kind = state.players[target.owner].items[target.index];
            if (target.owner != state.currentPlayer && !stealing) return "OBJETO DEL RIVAL";
            return Hint(kind);
        }

        private void UseItem(int index)
        {
            ItemKind kind = state.players[state.currentPlayer].items[index];
            Vector3 point = tableView.itemSlots[state.currentPlayer * 8 + index].modelAnchor.position;
            var model = tableView.itemSlots[state.currentPlayer * 8 + index].modelInstance;
            int oldHealth = state.players[state.currentPlayer].health;
            if (!state.UseItem(state.currentPlayer, index))
            {
                eventText = "Ahora no puedes usar ese objeto."; captionUntil = Time.time + 1.8f; return;
            }
            EmitState("USE " + index);
            ItemFeedback(kind, point, model, oldHealth != state.players[state.currentPlayer].health);
        }

        private void Steal(int index)
        {
            if (index >= state.players[state.Other].items.Count) return;
            ItemKind kind = state.players[state.Other].items[index];
            Vector3 point = tableView.itemSlots[state.Other * 8 + index].modelAnchor.position;
            var model = tableView.itemSlots[state.Other * 8 + index].modelInstance;
            int oldHealth = state.players[state.currentPlayer].health;
            if (!state.StealAndUse(index))
            {
                eventText = "No puedes robar ese objeto ahora."; captionUntil = Time.time + 1.8f; return;
            }
            stealing = false; ItemFeedback(kind, point, model, oldHealth != state.players[state.currentPlayer].health);
        }

        private void ItemFeedback(ItemKind kind, Vector3 point, GameObject model, bool healthChanged)
        {
            string result = state.message;
            bool privateResult = kind == ItemKind.Lupa || kind == ItemKind.Telefono;
            privateClue = hoverText = "";
            eventText = (Mine ? "Usas " : "El rival usa ") + ItemName(kind) + "...";
            captionUntil = float.PositiveInfinity;
            pendingGate = true;
            if (tableView != null) tableView.FocusItem(point);
            StartCoroutine(ItemSequence(kind,model,result,privateResult,healthChanged));
        }

        private IEnumerator ItemSequence(ItemKind kind, GameObject model, string result, bool privateResult, bool healthChanged)
        {
            yield return new WaitForSeconds(.45f);
            if (audioManager != null) audioManager.Play(audioManager.item);
            if (tableView != null) yield return tableView.PresentItemUse(model, kind, state.currentPlayer,
                () => tableView.RefreshHealth(state));
            else yield return new WaitForSeconds(.65f);
            SyncWorld();
            if (privateResult)
            {
                // En red, la pista solo se dibuja en el ordenador de quien usó el objeto.
                privateClue = Mine ? result : "El rival está consultando una información que solo ve él.";
                eventText = "Información privada para el jugador activo.";
                awaitingItemRead = true;
                // Leave enough time to read the clue, then restore the table
                // automatically. Input stays locked so a click cannot leak it.
                yield return new WaitForSeconds(5f);
                awaitingItemRead = false;
                privateClue = "";
                if(tableView!=null)tableView.ReturnOverview();
                yield return new WaitForSeconds(.65f);
                FinishItem();
                yield break;
            }
            eventText = result;
            if (healthChanged && tableView != null) tableView.FocusHealth(state.currentPlayer);
            yield return new WaitForSeconds(1.8f);
            string comment = TakeComment(state.awaitingReload ? "No quedan balas reales. Se prepara otra carga." :
                state.magazine.Count == 1 ? "Solo queda una." :
                kind == ItemKind.Esposas ? "El rival tendrá que esperar." :
                kind == ItemKind.Pildoras && healthChanged ? "La suerte también juega." : "");
            if (!string.IsNullOrEmpty(comment))
            {
                eventText = comment;
                yield return new WaitForSeconds(1.2f);
            }
            if (tableView != null) tableView.ReturnOverview();
            yield return new WaitForSeconds(.65f);
            FinishItem();
        }

        private void FinishItem()
        {
            if(TryAutomaticReload())return;
            pendingGate = false;
            gate = state.MatchOver || state.awaitingNextRound || state.awaitingReload;
            if (gate) eventText = state.message;
            captionUntil = Time.time + 3.5f;
            interactionUntil = Time.time + .2f;
            if (state.MatchOver) BeginFinale();
        }

        private static string ItemName(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.Adrenalina: return "la adrenalina";
                case ItemKind.Bebida: return "la bebida";
                case ItemKind.Esposas: return "las esposas";
                case ItemKind.Lupa: return "la lupa";
                case ItemKind.Pildoras: return "las píldoras";
                case ItemKind.Telefono: return "el teléfono";
                default: return "el cigarrillo";
            }
        }

        private string TakeComment(string candidate)
        {
            if (string.IsNullOrEmpty(candidate) || candidate == lastComment || Time.time-lastCommentAt < 8f) return "";
            lastComment = candidate;
            lastCommentAt = Time.time;
            return candidate;
        }

        private void Shoot(bool atSelf)
        {
            int shooter = state.currentPlayer;
            if (!state.Shoot(atSelf)) return;
            EmitState("FIRE " + (atSelf ? 1 : 0));
            bool live = state.lastDamage;
            string result = state.message;
            aiming = false; pendingTarget = -1; privateClue = "";
            eventText = shooter == localSeat || localSeat < 0 ? "Contienes la respiración..." : "El rival aprieta el gatillo...";
            hoverText = "";
            captionUntil = float.PositiveInfinity;
            // En red no hay que entregar el ratón: solo se para en fin de ronda o de partida.
            nextGate = (net == null && state.currentPlayer != shooter) ||
                       state.awaitingReload || state.awaitingNextRound || state.MatchOver;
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
                        captionUntil = float.PositiveInfinity;
                        if (audioManager != null) audioManager.Shoot(live, atSelf);
                        tableView.RefreshHealth(state);
                    },
                    () => StartCoroutine(ShotAftermath(shooter,result,live,atSelf)));
            }
            else
            {
                eventText = result;
                if (audioManager != null) audioManager.Shoot(live, atSelf);
                StartCoroutine(ShotAftermath(shooter,result,live,atSelf));
            }
        }

        private IEnumerator ShotAftermath(int shooter, string result, bool live, bool atSelf)
        {
            // The match has resolved, but the next player is only announced
            // once the reaction, health presentation and this pause finish.
            eventText = result;
            yield return new WaitForSeconds(1f);
            string candidate = state.MatchOver || state.awaitingNextRound ? "La mesa se queda en silencio." :
                state.awaitingReload ? "No quedan balas reales. Se prepara otra carga." :
                state.magazine.Count == 1 ? "Solo queda una." :
                !live && atSelf ? "Sigues al mando. Piensa el siguiente movimiento." :
                !live ? "Esta vez has tenido suerte." :
                state.players[state.lastTarget].health == 1 ? "Una vida. Cada decisión pesa." : "";
            string comment = TakeComment(candidate);
            if (!string.IsNullOrEmpty(comment)) eventText = comment;
            yield return new WaitForSeconds(AfterShotSeconds-1f);
            if(TryAutomaticReload())yield break;
            pendingGate = false;
            gate = nextGate;
            privateClue = hoverText = "";
            if (state.MatchOver)
            {
                BeginFinale();
                yield break;
            }
            if (nextGate)
            {
                if (!state.awaitingNextRound) SyncWorld();
                eventText = state.awaitingNextRound || state.awaitingReload ? result :
                    $"Entrega el control al jugador {state.currentPlayer+1}. Continúa cuando esté listo.";
            }
            else if (net == null) eventText = state.currentPlayer == shooter ? "Conservas el turno. Decide con calma." : result;
            else
            {
                // Sin pantalla de entrega: la cámara pasa directamente al asiento del que juega.
                if (state.currentPlayer != shooter) SyncWorld();
                eventText = state.currentPlayer == shooter
                    ? (Mine ? "Conservas el turno. Decide con calma." : "El rival conserva el turno.")
                    : (Mine ? "Tu turno. Decide con calma." : "Turno del rival.");
            }
            captionUntil = Time.time + 4f;
            interactionUntil = Time.time + .25f;
        }

        private void SyncWorld()
        {
            if (tableView == null) return;
            tableView.SetSeat(state.currentPlayer);
            tableView.SetAmmo(state);
            tableView.RefreshHealth(state);
            tableView.RefreshItems(state);
        }

        private bool TryAutomaticReload()
        {
            if(!state.awaitingReload || state.MatchOver || state.awaitingNextRound)return false;
            // Finish the current result first; then discard the leftover blanks
            // and start the new charge without a separate reload click.
            state.LoadMagazine();
            pendingGate=false;
            aiming=stealing=awaitingItemRead=false;
            pendingTarget=-1;
            SyncWorld();
            PresentLoad();
            return true;
        }

        private void PresentLoad()
        {
            gate = true;
            showLoadSummary = true;
            pendingTarget = -1;
            privateClue = hoverText = "";
            eventText = "Observa la carga. El orden sigue oculto.";
            interactionUntil = Time.time + LoadObservationSeconds;
            captionUntil = float.PositiveInfinity;
            if (tableView != null)
            {
                tableView.ShowLoadPreview(state);
                tableView.PresentReload();
            }
            if (audioManager != null) audioManager.Play(audioManager.reload);
        }

        private void AdvanceGate()
        {
            if (pendingGate || awaitingItemRead || Time.time < interactionUntil || state.MatchOver ||
                !(gate || state.awaitingNextRound || state.awaitingReload)) return;
            if (state.awaitingNextRound)
            {
                state.BeginRound();
                if (tableView != null) tableView.ResetFigures();
                SyncWorld();
                PresentLoad();
            }
            else if (state.awaitingReload)
            {
                state.LoadMagazine();
                SyncWorld();
                PresentLoad();
            }
            else
            {
                gate = false;
                eventText = net == null ? $"Jugador {state.currentPlayer+1}: elige con calma." :
                    Mine ? "Tu turno. Decide con calma." : "Turno del rival.";
                showLoadSummary = false;
                captionUntil = Time.time + 3.5f;
                interactionUntil = Time.time + .65f;
                if (tableView != null)
                {
                    tableView.HideLoadPreview();
                    tableView.ReturnOverview();
                }
                if (audioManager != null) audioManager.Play(audioManager.click);
            }
            EmitState("ADVANCE");
        }

        private void BeginFinale()
        {
            if (finale != null) return;
            if (tableView != null) tableView.ShowDefeated(1 - state.winner);
            finale = new MatchFinale(tableView != null ? tableView.tableCamera : null, state);
            if (audioManager != null) audioManager.PlayEndingMusic();
        }

        private void NewMatch()
        {
            // En red cualquiera de los dos puede pedir la revancha; si los dos la piden a la
            // vez, la segunda llega con la partida ya empezada y se ignora en los dos lados.
            if (net != null && !state.MatchOver) return;
            StopAllCoroutines();
            finale?.Dispose();
            finale = null;
            if (audioManager != null) audioManager.PlayGameMusic();
            state.StartMatch();
            EmitState("REMATCH");
            gate = true; aiming = stealing = pendingGate = awaitingItemRead = false;
            pendingTarget = -1;
            lastComment = ""; lastCommentAt = -100f;
            if (tableView != null)
            {
                tableView.ResetFigures();
                tableView.ResetLifeIndicators();
            }
            SyncWorld();
            PresentLoad();
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnGUI()
        {
            if (state == null && net == null && lostAt < 0) return;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            if (lostAt >= 0 || state == null)
            {
                Styles();
                string waiting = net == null || net.Session.Status == NetStatus.Listening
                    ? "ESPERANDO AL RIVAL\nPuerto " + (net != null ? net.Session.Port : NetSession.DefaultPort)
                    : "CONECTANDO CON EL RIVAL...";
                Text(new Rect(245, 300, 790, 120), lostAt >= 0 ? lostMessage : waiting, centered, centeredShadow);
                return;
            }
            if (EntranceRunning) { entrance.Draw(); return; }
            if (finale != null)
            {
                finale.Draw(NewMatch, QuitGame);
                return;
            }
            Styles();
            DrawTargetGlow();
            if (!pendingGate && (gate || state.MatchOver || state.awaitingNextRound || state.awaitingReload))
            {
                string heading = state.MatchOver ? $"GANA JUGADOR {state.winner + 1}" :
                                 state.awaitingNextRound ? "FIN DE RONDA" :
                                 state.awaitingReload ? (state.magazine.Count>0 ? "SIN BALAS REALES" : "CARGADOR VACÍO") :
                                 showLoadSummary ? $"RONDA {state.round} · NUEVA CARGA" :
                                 $"TURNO DE JUGADOR {state.currentPlayer + 1}";
                Text(new Rect(245, 555, 790, 38), heading, medium, mediumShadow);
                string detail = showLoadSummary && !state.MatchOver
                    ? $"{state.liveLoaded} {(state.liveLoaded == 1 ? "REAL" : "REALES")}  ·  {state.blankLoaded} DE FOGUEO\nEl orden es desconocido."
                    : eventText;
                Text(new Rect(245, 594, 790, 54), detail, centered, centeredShadow);
                Text(new Rect(245, 649, 790, 40), Time.time < interactionUntil ? (showLoadSummary ? "OBSERVA LA CARGA..." : "UN MOMENTO...") :
                    !MyGate ? "ESPERANDO A QUE EL RIVAL CONTINÚE..." :
                    showLoadSummary ? "ESPACIO O CLIC CUANDO ESTÉS LISTO" :
                    net != null ? "ESPACIO O CLIC PARA CONTINUAR" : "ENTREGA EL CONTROL · ESPACIO O CLIC PARA CONTINUAR", small, smallShadow);
                return;
            }
            if (awaitingItemRead)
            {
                Text(new Rect(245,552,790,30),Mine ? "INFORMACIÓN PRIVADA · SOLO PARA TI" : "INFORMACIÓN PRIVADA DEL RIVAL",small,smallShadow);
                Text(new Rect(245,586,790,52),privateClue,centered,centeredShadow);
                Text(new Rect(245,650,790,34),Mine ? "MEMORIZA LA PISTA · LA CÁMARA VOLVERÁ SOLA" : "LA CÁMARA VOLVERÁ SOLA",small,smallShadow);
                return;
            }
            if (pendingTarget >= 0 && aiming && !pendingGate && Mine)
            {
                Vector2 mouse=Mouse.current!=null ? GuiPoint(Mouse.current.position.ReadValue()) : new Vector2(-1,-1);
                Text(RightChoice,"CAMBIAR OBJETIVO",small,smallShadow);
                if (RightChoice.Contains(mouse))
                {
                    Color previous = GUI.color;
                    GUI.color = new Color(Ink.r, Ink.g, Ink.b, .65f);
                    GUI.DrawTexture(new Rect(560,678,160,1),Texture2D.whiteTexture);
                    GUI.color = previous;
                }
                return;
            }
            if (pendingGate)
            {
                Text(new Rect(245,596,790,82),eventText,centered,centeredShadow);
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

        private void DrawTargetGlow()
        {
            if (!aiming || gate || pendingGate || awaitingItemRead || Mouse.current == null ||
                Time.time < interactionUntil || !Mine) return;
            Vector2 point = GuiPoint(Mouse.current.position.ReadValue());
            if (pendingTarget >= 0 && RightChoice.Contains(point)) return;
            WorldHotspot target = Hit(Mouse.current);
            if (target == null) return;
            bool self = target.role == WorldHotspot.Role.SelfTarget && target.owner == state.currentPlayer;
            bool rival = target.role == WorldHotspot.Role.Body && target.owner == state.Other;
            if (!self && !rival) return;
            Color previous = GUI.color;
            Color tint = self ? new Color(.20f, .65f, 1f) : new Color(1f, .18f, .12f);
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 3f) * .08f;
            GUI.color = new Color(tint.r, tint.g, tint.b, .55f);
            GUI.DrawTexture(new Rect(point.x - 56 * pulse, point.y - 56 * pulse, 112 * pulse, 112 * pulse), choiceGlow);
            GUI.color = new Color(tint.r, tint.g, tint.b, .85f);
            GUI.DrawTexture(new Rect(point.x - 15, point.y - 15, 30, 30), choiceGlow);
            GUI.color = previous;
        }

        private void DrawChoice(Rect area,string key,string label,bool available,bool hovered)
        {
            Color previous=GUI.color;
            float breathe=1f+Mathf.Sin(Time.unscaledTime*2.1f)*.10f;
            float strength=available ? (hovered ? .44f : .24f)*breathe : .08f;
            GUI.color=new Color(1f,.74f,.32f,strength);
            GUI.DrawTexture(new Rect(area.center.x-88,area.y+7,176,82),choiceGlow);
            var letterRect=new Rect(area.x,area.y+18,area.width,48);
            GUI.color=new Color(1f,.72f,.30f,available ? (hovered ? .32f : .15f) : .05f);
            foreach(var offset in new[]{new Vector2(-2,0),new Vector2(2,0),new Vector2(0,-2),new Vector2(0,2)})
                GUI.Label(new Rect(letterRect.x+offset.x,letterRect.y+offset.y,letterRect.width,letterRect.height),key,choiceLetter);
            GUI.color=available ? (hovered ? new Color(1f,.89f,.62f) : Ink) : new Color(.55f,.52f,.45f);
            GUI.Label(letterRect,key,choiceLetter);
            GUI.Label(new Rect(area.x,area.y+76,area.width,32),label,choiceCaption);
            GUI.color=new Color(1f,.72f,.30f,strength*.7f);
            GUI.DrawTexture(new Rect(area.center.x-31,area.y+117,62,1),Texture2D.whiteTexture);
            GUI.color=previous;
        }

        private static Texture2D SoftGlow()
        {
            var glow=new Texture2D(128,64,TextureFormat.RGBA32,false);
            for(int y=0;y<64;y++)for(int x=0;x<128;x++)
            {
                float dx=(x-63.5f)/63.5f,dy=(y-31.5f)/31.5f;
                float alpha=Mathf.Exp(-(dx*dx+dy*dy)*4.8f)*Mathf.Clamp01(1f-dx*dx-dy*dy);
                glow.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            glow.Apply();glow.wrapMode=TextureWrapMode.Clamp;
            return glow;
        }

        private void Styles()
        {
            if (large != null) return;
            large = new GUIStyle(GUI.skin.label) { fontSize = 40, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, normal = { textColor = Ink } };
            medium = new GUIStyle(large) { fontSize = 22 };
            small = new GUIStyle(large) { fontSize = 16 };
            centered = new GUIStyle(large) { fontSize = 19, wordWrap = true };
            choiceLetter=new GUIStyle(large){fontSize=36,normal={textColor=Color.white}};
            choiceCaption=new GUIStyle(small){fontSize=18,normal={textColor=Color.white}};
            choiceGlow=SoftGlow();
            mediumShadow = new GUIStyle(medium); mediumShadow.normal.textColor = Color.black;
            smallShadow = new GUIStyle(small); smallShadow.normal.textColor = Color.black;
            centeredShadow = new GUIStyle(centered); centeredShadow.normal.textColor = Color.black;
        }

        private void OnDestroy()
        {
            finale?.Dispose();
            if(choiceGlow!=null)Destroy(choiceGlow);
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
