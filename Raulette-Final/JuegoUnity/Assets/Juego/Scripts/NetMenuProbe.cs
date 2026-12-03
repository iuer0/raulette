#if UNITY_EDITOR
using System;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lacetania.Roulette
{
    // PvP en red (Docs/PVP.md, paso 5): recorrido completo desde el menú real, contra un rival
    // simulado por TCP. A: este ordenador crea la partida. B: este ordenador se une por IP.
    // En los dos casos: pantalla de red, selección de personajes en red, tutorial, entrada al
    // aula y GameScreen en red con el par y la semilla acordados. Se lanza con NetPlayModeQA.RunMenu.
    public sealed class NetMenuProbe : MonoBehaviour
    {
        public const string Flag = "NetMenuQA";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private bool finished;
        private CharacterRoster roster;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            DontDestroyOnLoad(new GameObject("Net_Menu_Probe").AddComponent<NetMenuProbe>().gameObject);
        }

        private void Awake() => Application.logMessageReceived += OnLog;
        private void OnDestroy() => Application.logMessageReceived -= OnLog;

        private void OnLog(string message, string trace, LogType type)
        {
            bool desync = type == LogType.Warning && message.StartsWith("[PvP]");
            if (!finished && (type == LogType.Error || type == LogType.Exception || desync)) Fail(message + "\n" + trace);
        }

        private void Fail(string message)
        {
            if (finished) return;
            finished = true;
            Debug.Log("[NetMenuQA] FAILED: " + message);
            UnityEditor.EditorApplication.Exit(1);
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("[NetMenuQA] " + message);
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
            }
        }

        private IEnumerator Run()
        {
            roster = CharacterRoster.Load();
            Check(roster.characters.Length >= 2, "Catálogo de personajes vacío");
            string first = roster.characters[0].id, second = roster.characters[1].id;

            // ---------------- A: el menú crea la partida ----------------
            MenuConnection bridge = null;
            yield return Menu(b => bridge = b);
            var network = bridge.Network;
            bridge.OpenNetwork();
            Check(network.Visible && network.Current == NetLobbyMenu.Page.Home, "«EN RED» no abrió la pantalla de red");
            yield return new WaitForSecondsRealtime(.3f);

            network.OpenJoin();
            network.Address = "esto no es una ip";
            network.StartJoin();
            Check(network.Current == NetLobbyMenu.Page.Join && network.Message.Contains("IP VÁLIDA"), "IP inválida aceptada");
            network.Address = "127.0.0.1:" + FreePort();
            network.StartJoin();
            Check(network.Current == NetLobbyMenu.Page.Connecting, "No empezó a conectar");
            yield return Until(() => network.Current == NetLobbyMenu.Page.Join && network.Message.Contains("NO SE PUDO CONECTAR"),
                "error de conexión rechazada");
            Check(NetLink.Current == null, "Quedó una conexión fallida abierta");
            network.Back();
            Check(network.Current == NetLobbyMenu.Page.Home, "Atrás no volvió al inicio de la pantalla de red");

            network.StartHost();
            Check(network.Current == NetLobbyMenu.Page.Hosting && NetLink.Current == network.Link &&
                  network.Link.Session.Port == NetSession.DefaultPort, "Crear partida no escucha en el puerto 7777");
            var rival = NetLink.Join("127.0.0.1", NetSession.DefaultPort);
            var selection = bridge.Selection;
            yield return Until(() => { rival.Pump(); return rival.Ready && selection.Visible; }, "selección tras conectar");
            Check(!network.Visible && selection.Networked && selection.Player == 0, "El host no elige en el panel J1");
            yield return new WaitForSecondsRealtime(.3f);
            selection.Select(0);
            Check(selection.Confirm() && rival.ChooseCharacter(second), "Elección de personajes rechazada");
            yield return EnterGame(bridge, rival);
            var screen = FindFirstObjectByType<GameScreen>();
            Check(Read<int>(screen, "localSeat") == 0 && Read<MatchState>(screen, "state").seed == rival.Seed,
                  "La partida no usa el asiento o la semilla de la red");
            Check(CharacterSession.PlayerOne == first && CharacterSession.PlayerTwo == second, "Par de personajes distinto en la partida");
            // Primera pantalla de carga: la pasa el host y el rival recibe ADVANCE.
            yield return Until(() => Idle(screen) && Read<bool>(screen, "gate"), "carga inicial", 20f);
            Call(screen, "AdvanceFromInput");
            yield return Until(() => { rival.Pump(); return rival.TryTake(out string action) && action.StartsWith("ADVANCE #"); }, "ADVANCE en el rival");
            rival.Dispose();
            yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu", "vuelta al menú tras la desconexión", 15f);
            Check(NetLink.Current == null, "La conexión siguió abierta en el menú");
            // Paso 6: al volver, el menú abre solo la pantalla de red con el motivo.
            yield return Until(() => (bridge = FindFirstObjectByType<MenuConnection>()) != null && bridge.Network.Visible &&
                                     bridge.Network.Message.Contains("CERRADO"), "pantalla de red con el motivo", 30f);
            Debug.Log("[NetMenuQA] PASS A: crear partida, IP inválida, conexión rechazada, selección, entrada, desconexión y motivo en el menú");

            // ---------------- B: el menú se une a otro ----------------
            yield return Menu(b => bridge = b);
            network = bridge.Network;
            selection = bridge.Selection;
            var host = NetLink.Host(0);
            yield return Join(bridge, host);
            // Atrás en la selección en red: vuelve a la pantalla de red y cierra la conexión.
            selection.Back();
            Check(network.Visible && network.Current == NetLobbyMenu.Page.Home && NetLink.Current == null, "Atrás no volvió a la pantalla de red");
            yield return Until(() => { host.Pump(); return host.Lost; }, "el host nota que el cliente se fue");
            host.Dispose();

            host = NetLink.Host(0);
            yield return Join(bridge, host);
            Check(PlayerPrefs.GetString("Raulette.Red.UltimaIP") == "127.0.0.1:" + host.Session.Port, "No se recordó la última IP");
            // Empate: los dos eligen el primero a la vez; se lo queda el host.
            selection.Select(0);
            Check(selection.Confirm() && host.ChooseCharacter(first), "Elección simultánea rechazada");
            yield return Until(() => { host.Pump(); return selection.NetMessage.Contains("YA ES DE J1"); }, "aviso de empate");
            yield return new WaitForSecondsRealtime(.3f);
            selection.Select(1);
            Check(selection.Confirm(), "El cliente no pudo elegir otro");
            yield return EnterGame(bridge, host);
            screen = FindFirstObjectByType<GameScreen>();
            Check(Read<int>(screen, "localSeat") == 1 && Read<MatchState>(screen, "state").seed == host.Seed, "El cliente no juega en el asiento 1");
            Check(CharacterSession.PlayerOne == first && CharacterSession.PlayerTwo == second, "Par distinto tras el empate");
            // La carga inicial es del host: el cliente no puede pasarla, la pasa el ADVANCE del rival.
            yield return Until(() => Idle(screen) && Read<bool>(screen, "gate"), "carga inicial del cliente", 20f);
            Call(screen, "AdvanceFromInput");
            Check(Read<bool>(screen, "gate"), "El cliente pasó una pantalla que no le tocaba");
            Check(host.Send("ADVANCE"), "El host no pudo enviar ADVANCE");
            yield return Until(() => { host.Pump(); return !Read<bool>(screen, "gate"); }, "ADVANCE del host aplicado");
            typeof(GameScreen).GetMethod("LeaveToMenu", Private).Invoke(screen, new object[] { null });   // Escape: sin motivo
            yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu", "salir al menú", 10f);
            yield return Until(() => { host.Pump(); return host.Lost; }, "el host nota la salida");
            host.Dispose();

            finished = true;
            Debug.Log("[NetMenuQA] PASS B: unirse por IP, última IP recordada, atrás en la selección, empate, asiento 1 y salida");
            UnityEditor.EditorApplication.Exit(0);
        }

        private IEnumerator Menu(Action<MenuConnection> found)
        {
            MenuConnection bridge = null;
            yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu" &&
                                     (bridge = FindFirstObjectByType<MenuConnection>()) != null, "menú", 15f);
            yield return Until(() => !bridge.IntroRunning, "intro del menú", 20f);
            yield return new WaitForSecondsRealtime(.5f);
            found(bridge);
        }

        private IEnumerator Join(MenuConnection bridge, NetLink host)
        {
            var network = bridge.Network;
            bridge.OpenNetwork();
            Check(network.Visible, "No se abrió la pantalla de red");
            network.OpenJoin();
            network.Address = "127.0.0.1:" + host.Session.Port;
            network.StartJoin();
            yield return Until(() => { host.Pump(); return host.Ready && bridge.Selection.Visible; }, "selección tras unirse");
            Check(bridge.Selection.Networked && bridge.Selection.Player == 1, "El cliente no elige en el panel J2");
            yield return new WaitForSecondsRealtime(.3f);
        }

        private IEnumerator EnterGame(MenuConnection bridge, NetLink rival)
        {
            yield return Until(() => { rival.Pump(); return !bridge.Selection.Visible; }, "selección completa");
            if (bridge.Tutorial.Visible)
            {
                yield return new WaitForSecondsRealtime(.3f);
                bridge.Tutorial.ReadPointer(new Vector2(-390, 230));
            }
            yield return Until(() => { rival.Pump(); return SceneManager.GetActiveScene().name == "Juego"; }, "entrada al aula", 15f);
            GameScreen screen = null;
            yield return Until(() => (screen = FindFirstObjectByType<GameScreen>()) != null && Read<MatchState>(screen, "state") != null,
                "partida en red creada");
            yield return Until(() => { rival.Pump(); return !screen.EntranceRunning; }, "paseo hasta la silla", 30f);
        }

        private static bool Idle(GameScreen screen) =>
            !Read<bool>(screen, "pendingGate") && Time.time >= Read<float>(screen, "interactionUntil");

        private static T Read<T>(GameScreen screen, string field) => (T)typeof(GameScreen).GetField(field, Private).GetValue(screen);
        private static void Call(GameScreen screen, string method) => typeof(GameScreen).GetMethod(method, Private).Invoke(screen, null);

        private static int FreePort()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            int port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            return port;
        }

        private static IEnumerator Until(Func<bool> condition, string name, float seconds = 10f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) Check(false, "Tiempo agotado: " + name);
                yield return null;
            }
        }
    }
}
#endif
