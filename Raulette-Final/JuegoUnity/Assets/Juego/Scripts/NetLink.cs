using System;
using System.Collections.Generic;

namespace Lacetania.Roulette
{
    // Partida en red ya preparada para jugar (Docs/PVP.md, paso 3): la conexión, el asiento
    // local y la semilla compartida. El host elige la semilla y la envía como primera línea
    // («SEED <n>»); a partir de ahí todas las líneas son acciones del rival, que se guardan
    // en orden hasta que GameScreen pueda aplicarlas.
    //
    // NetLink.Current es la partida en red activa y sobrevive al cambio de escena; null
    // significa hotseat. No depende de Unity salvo el reinicio al entrar en Play Mode.
    public sealed class NetLink : IDisposable
    {
        public const string HostArgument = "-raulette-host";
        public const string JoinArgument = "-raulette-join";
        private const string SeedPrefix = "SEED ";

        public static NetLink Current { get; set; }

        private const string CharPrefix = "CHAR ";

        private readonly NetSession session;
        private readonly Queue<string> actions = new Queue<string>();
        private readonly int hostSeed;
        private readonly string[] choices = new string[2];

        public int LocalSeat { get; }
        public int RemoteSeat => 1 - LocalSeat;
        public int Seed { get; private set; }
        public bool Ready { get; private set; }
        public string LostReason { get; private set; }
        public bool Lost => LostReason != null;
        public NetSession Session => session;

        private NetLink(NetSession session, int seat, int hostSeed)
        {
            this.session = session;
            LocalSeat = seat;
            this.hostSeed = hostSeed;
        }

        public static NetLink Host(int port = NetSession.DefaultPort, NetSession session = null)
        {
            var link = new NetLink(session ?? new NetSession(), 0, MatchState.NewSeed());
            link.session.Host(port);
            return link;
        }

        public static NetLink Join(string address, int port = NetSession.DefaultPort, NetSession session = null)
        {
            var link = new NetLink(session ?? new NetSession(), 1, 0);
            link.session.Connect(address, port);
            return link;
        }

        // Para probar sin menú: «-raulette-host [puerto]» o «-raulette-join ip[:puerto]».
        public static NetLink FromCommandLine(string[] args)
        {
            if (args == null) return null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == HostArgument)
                {
                    int port = NetSession.DefaultPort;
                    if (i + 1 < args.Length && int.TryParse(args[i + 1], out int custom)) port = custom;
                    return Host(port);
                }
                if (args[i] == JoinArgument && i + 1 < args.Length &&
                    NetSession.TryParseAddress(args[i + 1], out string address, out int joinPort))
                    return Join(address, joinPort);
            }
            return null;
        }

        // Hilo principal, una vez por fotograma.
        public void Pump()
        {
            while (session.Poll(out var next))
            {
                switch (next.kind)
                {
                    case NetEventKind.Connected:
                        if (LocalSeat == 0)
                        {
                            Seed = hostSeed;
                            Ready = session.Send(SeedPrefix + hostSeed);
                        }
                        break;
                    case NetEventKind.Line:
                        if (Ready && next.text == DesyncMessage) Fail(DesyncReason);
                        else if (Ready && next.text.StartsWith(CharPrefix, StringComparison.Ordinal)) ReceiveCharacter(next.text);
                        else if (Ready) actions.Enqueue(next.text);
                        else if (LocalSeat == 1 && next.text.StartsWith(SeedPrefix, StringComparison.Ordinal) &&
                                 int.TryParse(next.text.Substring(SeedPrefix.Length), out int seed))
                        {
                            Seed = seed;
                            Ready = true;
                        }
                        else Fail("El rival no siguió el protocolo de inicio.");
                        break;
                    case NetEventKind.Disconnected:
                        if (!Lost) LostReason = next.text;
                        break;
                }
            }
        }

        // ---------------- Personajes (paso 4) ----------------
        // Cada jugador elige el suyo y lo envía: «CHAR <asiento> <id>». Si los dos eligen el
        // mismo a la vez, se lo queda el host (asiento 0) y el cliente vuelve a elegir. Los
        // dos ordenadores aplican la misma regla, así que llegan al mismo par sin más mensajes.

        public string ChoiceFor(int seat) => choices[seat];
        public string LocalChoice => choices[LocalSeat];
        public string RemoteChoice => choices[RemoteSeat];
        public bool CharactersChosen => choices[0] != null && choices[1] != null;
        // Veces que este jugador perdió un personaje elegido a la vez que el host.
        public int LocalChoiceRejections { get; private set; }

        public bool ChooseCharacter(string id)
        {
            if (!Ready || Lost || LocalChoice != null || !IsCharacterId(id) || id == RemoteChoice) return false;
            choices[LocalSeat] = id;
            return session.Send(CharPrefix + LocalSeat + " " + id);
        }

        private static bool IsCharacterId(string id) =>
            !string.IsNullOrEmpty(id) && id.Length <= 64 && id.IndexOf(' ') < 0;

        private void ReceiveCharacter(string line)
        {
            string[] part = line.Split(' ');
            if (part.Length != 3 || part[1] != RemoteSeat.ToString() || !IsCharacterId(part[2]) || RemoteChoice != null)
            {
                Fail("El rival envió una elección de personaje no válida.");
                return;
            }
            string id = part[2];
            if (id == LocalChoice)
            {
                if (LocalSeat == 0) return;          // El host se lo queda; el rival elegirá otro.
                choices[LocalSeat] = null;            // Somos el cliente: hay que volver a elegir.
                LocalChoiceRejections++;
            }
            choices[RemoteSeat] = id;
        }

        public bool Send(string action) => Ready && !Lost && session.Send(action);
        public bool TryPeek(out string action) => TryGet(false, out action);
        public bool TryTake(out string action) => TryGet(true, out action);
        public int Pending => actions.Count;

        private bool TryGet(bool remove, out string action)
        {
            action = actions.Count > 0 ? (remove ? actions.Dequeue() : actions.Peek()) : null;
            return action != null;
        }

        // ---------------- Desincronización (paso 6) ----------------
        private const string DesyncMessage = "DESYNC";
        public const string DesyncReason = "Las dos partidas se han desincronizado.";

        // Las sumas de control no coinciden: se avisa al rival (para que vea el mismo motivo) y
        // se corta. Seguir jugaría dos partidas distintas sin que nadie lo notara.
        public void AbortDesync()
        {
            if (Lost) return;
            session.Send(DesyncMessage);
            Fail(DesyncReason);
        }

        private void Fail(string reason)
        {
            if (!Lost) LostReason = reason;
            session.Dispose();
        }

        public void Dispose()
        {
            session.Dispose();
            if (Current == this) Current = null;
        }

        public static void EndCurrent() => Current?.Dispose();

#if UNITY_5_3_OR_NEWER
        // Sin recarga de dominio, una conexión de la sesión de Play Mode anterior seguiría viva.
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode()
        {
            EndCurrent();
            UnityEngine.Application.quitting -= EndCurrent;
            UnityEngine.Application.quitting += EndCurrent;
        }
#endif
    }
}
