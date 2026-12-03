using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Lacetania.Roulette;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Lacetania.Editor
{
    // PvP en red (Docs/PVP.md, paso 2): pruebas de NetSession por loopback (127.0.0.1).
    // No abre escenas. Desde la terminal:
    // Unity -batchmode -projectPath . -executeMethod Lacetania.Editor.ValidateNetSession.Run -quit
    // Solo usa Unity para el menú y el log, así que también compila como programa de consola.
    public static class ValidateNetSession
    {
#if UNITY_EDITOR
        [MenuItem("Lacetania/Validar red (NetSession)")]
#endif
        public static void Run()
        {
            var watch = Stopwatch.StartNew();
            Parsing();
            ExchangeLines();
            HeartbeatKeepsIdleConnection();
            RivalClosing();
            SilentRival();
            ForeignPeers();
            ConnectionFailures();
            LockstepMatchOverTcp();
            CharacterLobby();
            Checksums();
            Log($"[Lacetania] Red OK: NetSession validada por loopback en {watch.ElapsedMilliseconds} ms.");
        }

        private static void Parsing()
        {
            Check(NetSession.TryParseAddress(" 192.168.1.20 ", out var host, out int port) && host == "192.168.1.20" && port == NetSession.DefaultPort, "IP sin puerto");
            Check(NetSession.TryParseAddress("10.0.0.5:9000", out host, out port) && host == "10.0.0.5" && port == 9000, "IP con puerto");
            Check(!NetSession.TryParseAddress("10.0.0.5:0", out _, out _) && !NetSession.TryParseAddress("10.0.0.5:99999", out _, out _) &&
                  !NetSession.TryParseAddress("10.0.0.5:abc", out _, out _) && !NetSession.TryParseAddress("", out _, out _) &&
                  !NetSession.TryParseAddress(":7777", out _, out _) && !NetSession.TryParseAddress("a b", out _, out _), "Dirección inválida aceptada");
            Check(NetSession.IsValidMessage("FIRE 1") && NetSession.IsValidMessage("CHAR 0 guille"), "Mensaje válido rechazado");
            Check(!NetSession.IsValidMessage(null) && !NetSession.IsValidMessage("") && !NetSession.IsValidMessage("a\nb") &&
                  !NetSession.IsValidMessage("a\rb") && !NetSession.IsValidMessage("PING") &&
                  !NetSession.IsValidMessage("HELLO RAULETTE 1") && !NetSession.IsValidMessage(new string('x', NetSession.MaxLineLength + 1)),
                  "Mensaje inválido o reservado aceptado");
            foreach (var address in NetSession.LocalAddresses())
                Check(IPAddress.TryParse(address, out var ip) && ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip),
                      "LocalAddresses devolvió " + address);
        }

        private static void ExchangeLines()
        {
            Pair(out var host, out var guest);
            using (host)
            using (guest)
            {
                Check(host.IsHost && !guest.IsHost && host.RemoteAddress == "127.0.0.1", "Roles o dirección remota incorrectos");
                Check(!host.Send("PING") && !guest.Send("línea\npartida"), "Send aceptó un mensaje reservado o con salto de línea");
                const int count = 300;
                var sender = new Thread(() => { for (int i = 0; i < count; i++) guest.Send($"C {i} ¿ñ?"); });
                sender.Start();
                for (int i = 0; i < count; i++) Check(host.Send($"H {i} ¡BALA REAL! píldoras"), "Send del host falló");
                sender.Join();
                var fromGuest = Lines(host, count);
                var fromHost = Lines(guest, count);
                for (int i = 0; i < count; i++)
                {
                    Check(fromGuest[i] == $"C {i} ¿ñ?", $"Orden o contenido roto del cliente en {i}: {fromGuest[i]}");
                    Check(fromHost[i] == $"H {i} ¡BALA REAL! píldoras", $"Orden o contenido roto del host en {i}: {fromHost[i]}");
                }
                bool reused = false;
                try { host.Connect("127.0.0.1"); } catch (InvalidOperationException) { reused = true; }
                Check(reused, "Una NetSession se pudo reutilizar");
            }
        }

        private static void HeartbeatKeepsIdleConnection()
        {
            // Latido cada 40 ms y corte a los 400: un segundo de silencio del juego no debe cortar.
            Pair(out var host, out var guest, heartbeatMs: 40, timeoutMs: 400);
            using (host)
            using (guest)
            {
                Thread.Sleep(1000);
                Check(host.IsConnected && guest.IsConnected, "El latido no mantuvo viva una conexión inactiva");
                Check(!host.Poll(out var stray) && !guest.Poll(out stray), "Un PING interno llegó al juego: " + stray);
            }
        }

        private static void RivalClosing()
        {
            Pair(out var host, out var guest);
            using (host)
            {
                guest.Dispose();
                Check(!guest.Send("FIRE 0") && guest.Status == NetStatus.Closed, "Se pudo enviar tras cerrar");
                Expect(host, NetEventKind.Disconnected, "cerrado la partida");
                Check(host.Status == NetStatus.Closed && !host.Send("FIRE 0"), "El host siguió conectado");
                Check(!guest.Poll(out var late), "El que cierra recibió un evento: " + late);
            }
            // Y al revés: el host se va.
            Pair(out host, out guest);
            using (guest)
            {
                host.Dispose();
                Expect(guest, NetEventKind.Disconnected, "cerrado la partida");
            }
        }

        private static void SilentRival()
        {
            // Un rival que saluda y luego se queda colgado (cable desconectado, proceso congelado).
            using (var host = new NetSession(heartbeatMs: 50, timeoutMs: 400))
            {
                Check(host.Host(0), "No se pudo escuchar");
                using (var raw = RawPeer(host.Port, "HELLO RAULETTE " + NetSession.ProtocolVersion))
                {
                    Expect(host, NetEventKind.Connected, null);
                    Expect(host, NetEventKind.Disconnected, "no responde");
                }
            }
        }

        private static void ForeignPeers()
        {
            using (var host = new NetSession())
            {
                Check(host.Host(0), "No se pudo escuchar");
                using (RawPeer(host.Port, "HELLO RAULETTE 999"))
                    Expect(host, NetEventKind.Disconnected, "otra versión");
            }
            using (var host = new NetSession())
            {
                Check(host.Host(0), "No se pudo escuchar");
                using (RawPeer(host.Port, "GET / HTTP/1.1"))
                    Expect(host, NetEventKind.Disconnected, "no hay una partida");
            }
        }

        private static void ConnectionFailures()
        {
            int free = FreePort();
            using (var guest = new NetSession(connectTimeoutMs: 3000))
            {
                guest.Connect("127.0.0.1", free);
                Expect(guest, NetEventKind.Disconnected, "No se pudo conectar");
            }
            using (var first = new NetSession())
            using (var second = new NetSession())
            {
                Check(first.Host(0), "No se pudo escuchar");
                Check(!second.Host(first.Port), "Dos hosts abrieron el mismo puerto");
                Expect(second, NetEventKind.Disconnected, "No se pudo abrir el puerto");
            }
            // Cerrar mientras se espera al rival no genera eventos ni deja el puerto ocupado.
            int port;
            using (var waiting = new NetSession())
            {
                Check(waiting.Host(0), "No se pudo escuchar");
                port = waiting.Port;
            }
            using (var again = new NetSession())
                Check(again.Host(port), "El puerto quedó ocupado tras cerrar la espera");
            // Paso 6: volver a crear partida en el mismo puerto justo después de una partida en la
            // que el host cerró primero (la conexión queda en TIME_WAIT en su lado).
            port = FreePort();
            for (int round = 0; round < 3; round++)
            {
                var host = new NetSession();
                Check(host.Host(port), $"No se pudo volver a crear partida en el puerto {port} (vez {round + 1})");
                using (var guest = new NetSession())
                {
                    guest.Connect("127.0.0.1", port);
                    Expect(guest, NetEventKind.Connected, null);
                    Expect(host, NetEventKind.Connected, null);
                    host.Dispose();
                    Expect(guest, NetEventKind.Disconnected, "cerrado");
                }
            }
        }

        // Paso 6: la suma de control viaja con las acciones; tiene que ser estable y cambiar con el estado.
        private static void Checksums()
        {
            var a = new MatchState(1234); a.StartMatch();
            var b = new MatchState(1234); b.StartMatch();
            Check(a.ChecksumText() == b.ChecksumText() && a.ChecksumText().Length == 8, "Misma partida, suma distinta");
            a.Shoot(false);
            Check(a.ChecksumText() != b.ChecksumText(), "La suma no cambió tras disparar");
            b.Shoot(false);
            Check(a.ChecksumText() == b.ChecksumText(), "Mismo disparo, suma distinta");
            // Se registra para comparar el valor entre plataformas (Linux, Windows, IL2CPP).
            var fixedState = new MatchState(7); fixedState.StartMatch();
            Log("[Lacetania] Suma de control de referencia (semilla 7): #" + fixedState.ChecksumText());
        }

        // Paso 1 + paso 2 juntos: dos «ordenadores», cada uno con su MatchState y su NetSession.
        // El host elige la semilla y la envía. Cada acción la decide solo el jugador en turno,
        // la aplica en su copia y la envía; el otro la aplica al recibirla. Al final, iguales.
        private static void LockstepMatchOverTcp()
        {
            Pair(out var hostNet, out var guestNet);
            using (hostNet)
            using (guestNet)
            {
                int seed = MatchState.NewSeed();
                Check(hostNet.Send("SEED " + seed), "No se envió la semilla");
                string seedLine = Lines(guestNet, 1)[0];
                var machines = new[]
                {
                    new Machine(0, hostNet, new MatchState(seed)),
                    new Machine(1, guestNet, new MatchState(int.Parse(seedLine.Substring(5)))),
                };
                foreach (var m in machines) m.state.StartMatch();
                int sent = 0;
                for (int guard = 0; guard < 4000 && !machines[0].state.MatchOver; guard++)
                {
                    foreach (var m in machines) m.AdvanceIfWaiting();
                    var mover = machines[machines[0].state.currentPlayer];
                    var watcher = machines[1 - mover.seat];
                    Check(watcher.state.currentPlayer == mover.seat, "Las réplicas no coinciden en el turno");
                    string action = mover.Decide();
                    Check(mover.net.Send(action), "No se pudo enviar " + action);
                    mover.Apply(action);
                    watcher.Apply(Lines(watcher.net, 1)[0]);
                    sent++;
                    Check(mover.state.Fingerprint() == watcher.state.Fingerprint(),
                          $"Desincronización por red tras {action}:\n  {mover.state.Fingerprint()}\n  {watcher.state.Fingerprint()}");
                }
                Check(machines[0].state.MatchOver && machines[1].state.MatchOver, "La partida en red no terminó");
                Log($"[Lacetania] Lockstep por TCP: semilla {seed}, {sent} acciones, gana el jugador {machines[0].state.winner + 1}.");
            }
        }

        // Paso 4: SEED y elección de personajes con NetLink.
        private static void CharacterLobby()
        {
            // Elección normal: cada uno el suyo; las acciones posteriores no se mezclan con CHAR.
            LinkPair(out var host, out var guest);
            using (host)
            using (guest)
            {
                Check(host.Seed == guest.Seed && host.LocalSeat == 0 && guest.LocalSeat == 1, "Semilla o asientos distintos");
                Check(!host.ChooseCharacter("") && !host.ChooseCharacter("dos palabras"), "Id de personaje inválido aceptado");
                Check(host.ChooseCharacter("guille") && !host.ChooseCharacter("raul"), "El host pudo elegir dos veces");
                Pump(guest, () => guest.RemoteChoice == "guille", "elección del host en el cliente");
                Check(!guest.ChooseCharacter("guille"), "El cliente pudo elegir el personaje ya tomado");
                Check(guest.ChooseCharacter("raul"), "El cliente no pudo elegir");
                Check(guest.Send("ADVANCE"), "No se envió una acción tras elegir");
                Pump(host, () => host.CharactersChosen && host.Pending == 1, "elección del cliente en el host");
                Check(host.ChoiceFor(0) == "guille" && host.ChoiceFor(1) == "raul" &&
                      guest.ChoiceFor(0) == "guille" && guest.ChoiceFor(1) == "raul", "Los dos lados no tienen el mismo par");
                Check(host.TryTake(out string action) && action == "ADVANCE" && host.Pending == 0, "CHAR se coló entre las acciones");
            }

            // Los dos eligen el mismo a la vez: gana el host y el cliente repite.
            LinkPair(out host, out guest);
            using (host)
            using (guest)
            {
                Check(host.ChooseCharacter("raul") && guest.ChooseCharacter("raul"), "Elección simultánea rechazada al enviar");
                Pump(guest, () => guest.LocalChoiceRejections == 1, "rechazo en el cliente");
                Pump(host, () => host.ChoiceFor(1) == null && !host.CharactersChosen, "host ignorando la elección repetida", 300);
                Check(guest.LocalChoice == null && guest.RemoteChoice == "raul" && !guest.CharactersChosen, "El cliente no perdió su elección");
                Check(!guest.ChooseCharacter("raul") && guest.ChooseCharacter("guille"), "El cliente no pudo volver a elegir");
                Pump(host, () => host.CharactersChosen, "segunda elección del cliente");
                Check(host.ChoiceFor(0) == "raul" && host.ChoiceFor(1) == "guille" &&
                      guest.ChoiceFor(0) == "raul" && guest.ChoiceFor(1) == "guille", "Par distinto tras el empate");
                Check(host.LocalChoiceRejections == 0 && !host.Lost && !guest.Lost, "El host perdió su elección o se cortó");
            }

            // Un CHAR con el asiento equivocado corta la partida.
            LinkPair(out host, out guest);
            using (host)
            using (guest)
            {
                Check(guest.Send("CHAR 0 guille"), "No se envió el CHAR falso");
                Pump(host, () => host.Lost, "corte por CHAR inválido");
                Check(host.LostReason.Contains("personaje"), "Motivo inesperado: " + host.LostReason);
            }
        }

        private static void LinkPair(out NetLink host, out NetLink guest)
        {
            host = NetLink.Host(0);
            guest = NetLink.Join("127.0.0.1", host.Session.Port);
            var h = host; var g = guest;
            Pump(null, () => { h.Pump(); g.Pump(); return h.Ready && g.Ready; }, "SEED");
        }

        private static void Pump(NetLink link, Func<bool> done, string what, int settleMs = 0)
        {
            var limit = Stopwatch.StartNew();
            while (limit.ElapsedMilliseconds < 5000)
            {
                link?.Pump();
                if (limit.ElapsedMilliseconds >= settleMs && done()) return;
                Thread.Sleep(2);
            }
            Check(false, "No llegó: " + what);
        }

        private sealed class Machine
        {
            public readonly int seat;
            public readonly NetSession net;
            public readonly MatchState state;
            private readonly Random hand;

            public Machine(int seat, NetSession net, MatchState state)
            {
                this.seat = seat;
                this.net = net;
                this.state = state;
                hand = new Random(state.seed * 31 + seat);
            }

            public void AdvanceIfWaiting()
            {
                if (state.awaitingNextRound) state.BeginRound();
                else if (state.awaitingReload) state.LoadMagazine();
            }

            public string Decide()
            {
                var items = state.players[seat].items;
                if (items.Count > 0 && hand.NextDouble() < .3) return "USE " + hand.Next(items.Count);
                return "FIRE " + (hand.NextDouble() < .3 ? 1 : 0);
            }

            public void Apply(string action)
            {
                string[] parts = action.Split(' ');
                if (parts[0] == "FIRE") state.Shoot(parts[1] == "1");
                else if (parts[0] == "USE") state.UseItem(state.currentPlayer, int.Parse(parts[1]));
                else throw new Exception("Acción desconocida: " + action);
            }
        }

        // ---------------- Ayudas ----------------

        private static void Pair(out NetSession host, out NetSession guest, int heartbeatMs = 2000, int timeoutMs = 10000)
        {
            host = new NetSession(heartbeatMs, timeoutMs);
            guest = new NetSession(heartbeatMs, timeoutMs);
            Check(host.Host(0), "No se pudo escuchar en loopback");
            Check(host.Status == NetStatus.Listening && host.Port > 0, "Estado de escucha incorrecto");
            guest.Connect("127.0.0.1", host.Port);
            Expect(guest, NetEventKind.Connected, null);
            Expect(host, NetEventKind.Connected, null);
            Check(host.IsConnected && guest.IsConnected, "Conectados sin estado Connected");
        }

        private static List<string> Lines(NetSession session, int count)
        {
            var lines = new List<string>(count);
            var limit = Stopwatch.StartNew();
            while (lines.Count < count)
            {
                if (session.Poll(out var next))
                {
                    Check(next.kind == NetEventKind.Line, "Se esperaba una línea y llegó " + next);
                    lines.Add(next.text);
                }
                else if (limit.ElapsedMilliseconds > 5000) Check(false, $"Solo llegaron {lines.Count} de {count} líneas");
                else Thread.Sleep(1);
            }
            return lines;
        }

        private static void Expect(NetSession session, NetEventKind kind, string contains)
        {
            var limit = Stopwatch.StartNew();
            while (limit.ElapsedMilliseconds < 5000)
            {
                if (session.Poll(out var next))
                {
                    Check(next.kind == kind && (contains == null || (next.text ?? "").Contains(contains)),
                          $"Se esperaba {kind} «{contains}» y llegó {next}");
                    return;
                }
                Thread.Sleep(2);
            }
            Check(false, $"No llegó {kind} «{contains}»");
        }

        // Cliente TCP «a mano» que envía una línea y luego calla.
        private static TcpClient RawPeer(int port, string firstLine)
        {
            var raw = new TcpClient("127.0.0.1", port);
            var bytes = new UTF8Encoding(false).GetBytes(firstLine + "\n");
            raw.GetStream().Write(bytes, 0, bytes.Length);
            return raw;
        }

        private static int FreePort()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            int port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            return port;
        }

        private static void Log(string message)
        {
#if UNITY_EDITOR
            UnityEngine.Debug.Log(message);
#else
            Console.WriteLine(message);
#endif
        }

        private static void Check(bool condition, string issue)
        {
            if (!condition) throw new Exception("[Lacetania] " + issue);
        }
    }
}
