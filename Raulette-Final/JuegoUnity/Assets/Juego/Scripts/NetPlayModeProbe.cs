#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lacetania.Roulette
{
    // PvP en red (Docs/PVP.md, paso 3): el GameScreen real juega como host (asiento 0) contra un
    // rival simulado (asiento 1) conectado por TCP de verdad, con su propio MatchState. El
    // asiento 0 se maneja con las mismas funciones que usa el ratón (Click, AdvanceFromInput).
    // El rival no espera a la presentación del GameScreen: le manda sus acciones en ráfaga, y
    // el GameScreen debe encolarlas y aplicarlas en orden. En cada turno los dos MatchState
    // tienen que coincidir. Se lanza con Lacetania.Editor.NetPlayModeQA.Run.
    public sealed class NetPlayModeProbe : MonoBehaviour
    {
        public const string Flag = "NetPlayModeQA";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private const float RealTimeLimit = 900f;

        private int port;
        private GameScreen screen;
        private TableView view;
        private NetLink rival;
        private MatchState replica;
        private System.Random hand;
        private bool gatePending;
        private int rivalActions, screenActions, guardChecks, rematches, checksums;
        private bool corruptNextShot, corruptionSent, expectDesync;
        private bool finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            // Antes de cargar la escena, para que GameScreen arranque en modo red y espere.
            NetLink.Current = NetLink.Host(0);
            var probe = new GameObject("Net_PlayMode_Probe").AddComponent<NetPlayModeProbe>();
            probe.port = NetLink.Current.Session.Port;
            DontDestroyOnLoad(probe.gameObject);
        }

        private T Read<T>(string name) => (T)typeof(GameScreen).GetField(name, Private).GetValue(screen);
        private object Call(string method, params object[] args) => typeof(GameScreen).GetMethod(method, Private).Invoke(screen, args);
        private MatchState Screen => Read<MatchState>("state");
        private NetLink ScreenNet => Read<NetLink>("net");

        private void Awake() => Application.logMessageReceived += OnLog;
        private void OnDestroy() => Application.logMessageReceived -= OnLog;

        private void OnLog(string message, string trace, LogType type)
        {
            bool desync = type == LogType.Warning && message.StartsWith("[PvP]") &&
                          !(expectDesync && message.StartsWith("[PvP] Desincronización"));
            if (finished || (type != LogType.Error && type != LogType.Exception && !desync)) return;
            Fail(message + "\n" + trace);
        }

        private void Fail(string message)
        {
            if (finished) return;
            finished = true;
            Debug.Log("[NetQA] FAILED: " + message);
            Time.timeScale = 1;
            UnityEditor.EditorApplication.Exit(1);
        }

        private void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("[NetQA] " + message);
        }

        private IEnumerator Start()
        {
            IEnumerator run = Run();
            while (true)
            {
                object current;
                try
                {
                    if (!run.MoveNext()) break;
                    current = run.Current;
                }
                catch (Exception e) { Fail(e.Message + "\n" + e.StackTrace); yield break; }
                yield return current;
                if (Time.realtimeSinceStartup > RealTimeLimit) { Fail("Tiempo total agotado"); yield break; }
            }
        }

        private IEnumerator Run()
        {
            yield return null;
            screen = FindFirstObjectByType<GameScreen>();
            Check(screen != null, "No hay GameScreen");
            view = screen.tableView;
            Check(Screen == null, "GameScreen empezó sin esperar al rival");
            yield return new WaitForSecondsRealtime(.5f);
            Check(Screen == null, "GameScreen empezó sin rival conectado");

            rival = NetLink.Join("127.0.0.1", port);
            yield return Until(() => { rival.Pump(); return rival.Ready && Screen != null; }, "conexión y semilla");
            Check(Read<int>("localSeat") == 0 && rival.LocalSeat == 1, "Asientos incorrectos");
            Check(rival.Seed == Screen.seed, "El rival recibió otra semilla");
            replica = new MatchState(rival.Seed);
            replica.StartMatch();
            gatePending = true;
            hand = new System.Random(rival.Seed);
            Time.timeScale = 4;

            for (int match = 0; match < 3; match++)
            {
                yield return PlayMatch();
                Check(Screen.MatchOver && replica.MatchOver && Screen.winner == replica.winner, "Final distinto");
                rematches++;
                if (match == 0)
                {
                    // Revancha pedida desde este ordenador (botón «Seguir jugando» o R).
                    Call("NewMatch");
                    Check(!Screen.MatchOver && Read<MatchFinale>("finale") == null, "La revancha local no empezó");
                    yield return Until(() => PumpRival() && !replica.MatchOver, "REMATCH en el rival");
                }
                else if (match == 1)
                {
                    // Los dos piden revancha a la vez: cada uno empieza la suya y descarta la del otro.
                    Call("NewMatch");
                    RivalRematch();
                    Check(rival.Send("REMATCH #" + replica.ChecksumText()), "No se envió REMATCH");
                    yield return new WaitForSecondsRealtime(.5f);
                }
                else
                {
                    // Revancha pedida por el rival.
                    RivalRematch();
                    Check(rival.Send("REMATCH #" + replica.ChecksumText()), "No se envió REMATCH");
                    yield return Until(() => PumpRival() && Read<MatchFinale>("finale") == null && !Screen.MatchOver, "REMATCH del rival aplicada");
                }
                yield return Synced("revancha");
            }

            // Cuarta partida: el rival manda un disparo con una suma de control falsa (paso 6).
            expectDesync = corruptNextShot = true;
            yield return PlayMatch();
            Check(corruptionSent, "No llegó el turno del rival para probar la desincronización");
            yield return Until(() => Read<float>("lostAt") >= 0, "aviso de desincronización");
            Check(Read<string>("lostMessage").Contains("desincronizado"), "Motivo: " + Read<string>("lostMessage"));
            yield return Until(() => { rival.Pump(); return rival.Lost; }, "DESYNC en el rival");
            Check(rival.LostReason == NetLink.DesyncReason, "El rival no recibió el motivo: " + rival.LostReason);
            yield return UntilReal(() => SceneManager.GetActiveScene().name == "MainMenu", "vuelta al menú", 15f);
            Check(NetLink.Current == null, "La conexión siguió abierta tras volver al menú");
            MenuConnection bridge = null;
            yield return UntilReal(() => (bridge = FindFirstObjectByType<MenuConnection>()) != null &&
                                         bridge.Network.Visible && bridge.Network.Message.Contains("DESINCRONIZADO"),
                                   "pantalla de red con el motivo al volver", 30f);
            rival.Dispose();

            finished = true;
            Time.timeScale = 1;
            Debug.Log($"[NetQA] PASS: 3 partidas en red completas, {rematches} revanchas (local, a la vez y del rival), {screenActions} acciones del host, " +
                      $"{rivalActions} del rival, {checksums} sumas de control comprobadas, {guardChecks} intentos fuera de turno ignorados, " +
                      "desincronización detectada en los dos lados y vuelta a la pantalla de red con el motivo.");
            UnityEditor.EditorApplication.Exit(0);
        }

        private IEnumerator PlayMatch()
        {
            for (int guard = 0; guard < 400; guard++)
            {
                PumpRival();
                if (replica.MatchOver)
                {
                    yield return Until(() => PumpRival() && Read<MatchFinale>("finale") != null, "pantalla final");
                    yield return Synced("final de partida");
                    yield break;
                }
                yield return Synced("turno");
                int owner = replica.awaitingNextRound ? (replica.round - 1) % 2 : replica.currentPlayer;
                if (gatePending && owner == 1) yield return RivalAdvance();
                else if (gatePending) yield return ScreenAdvance();
                else if (replica.currentPlayer == 1) yield return RivalTurn();
                else yield return ScreenTurn();
                if (corruptionSent) yield break;
            }
            Check(false, "La partida no terminó");
        }

        // ---------------- Asiento 0: el GameScreen, como lo usaría el ratón ----------------

        private bool ScreenIdle => !Read<bool>("pendingGate") && !Read<bool>("awaitingItemRead") &&
                                   Time.time >= Read<float>("interactionUntil") && ScreenNet.Pending == 0 &&
                                   Read<MatchFinale>("finale") == null;

        private IEnumerator ScreenAdvance()
        {
            yield return Until(() => PumpRival() && ScreenIdle && (Read<bool>("gate") || Screen.awaitingNextRound), "pantalla del host lista");
            Call("AdvanceFromInput");
            screenActions++;
            yield return null;
        }

        private IEnumerator ScreenTurn()
        {
            yield return Until(() => PumpRival() && ScreenIdle && !Read<bool>("gate"), "turno del host listo");
            var items = Screen.players[0].items;
            if (items.Count > 0 && hand.NextDouble() < .3)
            {
                int index = hand.Next(items.Count);
                Call("Click", view.itemSlots[index]);
                screenActions++;
                yield break;
            }
            Call("Click", view.gun.GetComponent<WorldHotspot>());
            Check(Read<bool>("aiming"), "El host no pudo coger el arma en su turno");
            screenActions++;
            bool atSelf = hand.NextDouble() < .3;
            WorldHotspot target = Target(atSelf ? 0 : 1, atSelf);
            yield return Until(() => PumpRival() && ScreenIdle, "arma en la mano");
            Call("Click", target);
            yield return Until(() => PumpRival() && ScreenIdle && Time.time >= Read<float>("confirmAfter"), "objetivo elegido");
            Call("Click", target);
            Check(Read<bool>("pendingGate"), "El segundo clic no disparó");
            screenActions++;
        }

        private WorldHotspot Target(int owner, bool self)
        {
            if (!self) return view.players[owner].GetComponent<WorldHotspot>();
            foreach (var spot in FindObjectsByType<WorldHotspot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (spot.role == WorldHotspot.Role.SelfTarget && spot.owner == owner) return spot;
            throw new Exception("Falta la zona para apuntarse a uno mismo");
        }

        // ---------------- Asiento 1: el rival simulado ----------------

        private IEnumerator RivalAdvance()
        {
            yield return TryOutOfTurnInput();
            AdvanceReplica();
            Check(rival.Send("ADVANCE #" + replica.ChecksumText()), "El rival no pudo enviar ADVANCE");
            rivalActions++;
        }

        private IEnumerator RivalTurn()
        {
            yield return TryOutOfTurnInput();
            var items = replica.players[1].items;
            if (items.Count > 0 && hand.NextDouble() < .3)
            {
                int index = hand.Next(items.Count);
                if (replica.UseItem(1, index))
                {
                    Check(rival.Send("USE " + index + " #" + replica.ChecksumText()), "No se envió USE");
                    AfterAction();
                    rivalActions++;
                    yield break;
                }
            }
            bool atSelf = hand.NextDouble() < .3;
            int target = atSelf ? 1 : 0;
            // Ráfaga: el GameScreen está aún presentando lo anterior y tiene que encolarlo todo.
            Send("AIM");
            if (hand.NextDouble() < .15) { Send("CANCEL"); Send("AIM"); }
            Send("TARGET " + target);
            if (hand.NextDouble() < .15) { Send("CLEAR"); Send("TARGET " + target); }
            if (corruptNextShot)
            {
                // Paso 6: una suma de control falsa tiene que cortar la partida en los dos lados.
                corruptNextShot = false;
                Send("FIRE " + (atSelf ? 1 : 0) + " #00000000");
                corruptionSent = true;
                yield break;
            }
            Check(replica.Shoot(atSelf), "El rival no pudo disparar en su turno");
            Send("FIRE " + (atSelf ? 1 : 0) + " #" + replica.ChecksumText());
            AfterAction();
        }

        private void Send(string action)
        {
            Check(rival.Send(action), "El rival no pudo enviar " + action);
            rivalActions++;
        }

        // Mientras le toca al rival, el ratón del host no debe hacer nada (ni enviar nada:
        // una acción del host fuera de turno haría fallar ApplyFromScreen).
        private IEnumerator TryOutOfTurnInput()
        {
            yield return Until(() => PumpRival() && ScreenIdle, "host en reposo antes del turno rival");
            if (Read<bool>("gate") || Screen.awaitingNextRound)
            {
                string before = Screen.Fingerprint();
                Call("AdvanceFromInput");
                Check(Read<bool>("gate") && Screen.Fingerprint() == before, "El host pasó una pantalla que le tocaba al rival");
            }
            else
            {
                Call("Click", view.gun.GetComponent<WorldHotspot>());
                Check(!Read<bool>("aiming"), "El host cogió el arma en el turno del rival");
            }
            guardChecks++;
            yield return new WaitForSecondsRealtime((float)hand.NextDouble() * .3f);
        }

        // Aplica en la réplica lo que el GameScreen (asiento 0) envía.
        private bool PumpRival()
        {
            rival.Pump();
            Check(!rival.Lost, "El rival perdió la conexión: " + rival.LostReason);
            while (rival.TryTake(out string line))
            {
                string[] part = line.Split(' ');
                string sum = part[part.Length - 1].StartsWith("#") ? part[part.Length - 1].Substring(1) : null;
                bool stateAction = part[0] == "FIRE" || part[0] == "USE" || part[0] == "ADVANCE" || part[0] == "REMATCH";
                Check(!stateAction || sum != null, "El host envió " + line + " sin suma de control");
                int owner = replica.awaitingNextRound ? (replica.round - 1) % 2 : replica.currentPlayer;
                bool hostTurn = !gatePending && !replica.MatchOver && replica.currentPlayer == 0;
                switch (part[0])
                {
                    case "AIM": case "TARGET": case "CLEAR": case "CANCEL":
                        Check(hostTurn, "El host envió " + line + " fuera de turno");
                        break;
                    case "FIRE":
                        Check(hostTurn && replica.Shoot(part[1] == "1"), "FIRE del host no aplicable: " + line);
                        Matches(sum, line);
                        AfterAction();
                        break;
                    case "USE":
                        Check(hostTurn && replica.UseItem(0, int.Parse(part[1])), "USE del host no aplicable: " + line);
                        Matches(sum, line);
                        AfterAction();
                        break;
                    case "ADVANCE":
                        Check(gatePending && owner == 0, "ADVANCE del host fuera de turno");
                        AdvanceReplica();
                        Matches(sum, line);
                        break;
                    case "REMATCH":
                        // Misma regla que GameScreen: si ya empezó otra (revancha a la vez), se ignora.
                        if (replica.MatchOver) { RivalRematch(); Matches(sum, line); }
                        break;
                    default:
                        Check(false, "Mensaje desconocido del host: " + line);
                        break;
                }
            }
            return true;
        }

        private void Matches(string sum, string line)
        {
            Check(sum == replica.ChecksumText(), $"Suma de control del host distinta en {line}: rival #{replica.ChecksumText()}");
            checksums++;
        }

        // Lo que GameScreen hace solo al terminar de presentar una acción.
        private void AfterAction()
        {
            if (replica.awaitingReload && !replica.MatchOver && !replica.awaitingNextRound)
            {
                replica.LoadMagazine();
                gatePending = true;
            }
            else if (replica.awaitingNextRound) gatePending = true;
        }

        private void AdvanceReplica()
        {
            if (replica.awaitingNextRound) replica.BeginRound();
            else if (replica.awaitingReload) replica.LoadMagazine();
            else gatePending = false;
        }

        private void RivalRematch()
        {
            replica.StartMatch();
            gatePending = true;
        }

        // ---------------- Esperas ----------------

        private IEnumerator Synced(string moment)
        {
            float deadline = Time.realtimeSinceStartup + 30f;
            while (!(PumpRival() && ScreenNet.Pending == 0 && Screen.Fingerprint() == replica.Fingerprint()))
            {
                if (Time.realtimeSinceStartup > deadline)
                    Check(false, $"Réplicas distintas ({moment})\n  host:  {Screen.Fingerprint()}\n  rival: {replica.Fingerprint()}");
                yield return null;
            }
        }

        private IEnumerator Until(Func<bool> condition, string name) => UntilReal(condition, name, 30f);

        private IEnumerator UntilReal(Func<bool> condition, string name, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) Check(false, "Tiempo agotado esperando: " + name);
                yield return null;
            }
        }
    }
}
#endif
