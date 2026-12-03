using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Lacetania.Roulette
{
    public enum NetStatus { Idle, Listening, Connecting, Connected, Closed }
    public enum NetEventKind { Connected, Line, Disconnected }

    public readonly struct NetEvent
    {
        public readonly NetEventKind kind;
        public readonly string text;   // Line: el mensaje. Disconnected: el motivo, listo para mostrar.

        public NetEvent(NetEventKind kind, string text)
        {
            this.kind = kind;
            this.text = text;
        }

        public override string ToString() => text == null ? kind.ToString() : kind + ": " + text;
    }

    // Conexión TCP entre dos ordenadores para el PvP por lockstep (Docs/PVP.md, paso 2).
    // Un host escucha y acepta a un solo rival; el cliente se conecta por IP. Se intercambian
    // líneas de texto UTF-8. No depende de Unity: los hilos de red solo encolan eventos y el
    // juego los recoge con Poll() desde Update, en el hilo principal.
    //
    // Protocolo interno (no llega al juego):
    //   HELLO RAULETTE <versión>  primera línea de cada lado; si no coincide, se corta.
    //   PING                      latido desde un hilo propio, para que una carga de escena
    //                             que bloquee el hilo principal no parezca una desconexión.
    // Si no llega nada durante timeoutMs, la conexión se da por perdida.
    public sealed class NetSession : IDisposable
    {
        public const int DefaultPort = 7777;
        public const int ProtocolVersion = 1;
        public const int MaxLineLength = 1024;
        private const string HelloPrefix = "HELLO RAULETTE ";
        private const string Ping = "PING";
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        private readonly ConcurrentQueue<NetEvent> inbox = new ConcurrentQueue<NetEvent>();
        private readonly object writeLock = new object();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly int heartbeatMs, timeoutMs, connectTimeoutMs;
        private TcpListener listener;
        private TcpClient client;
        private StreamWriter writer;
        private Timer heartbeat;
        private long lastReceivedMs, lastSentMs;
        private int closed;
        private volatile NetStatus status;

        public NetStatus Status => status;
        public bool IsHost { get; private set; }
        public bool IsConnected => status == NetStatus.Connected;
        // Puerto real de escucha (útil si se pidió el 0) o puerto al que se conecta el cliente.
        public int Port { get; private set; }
        public string RemoteAddress { get; private set; }

        public NetSession(int heartbeatMs = 2000, int timeoutMs = 10000, int connectTimeoutMs = 5000)
        {
            this.heartbeatMs = heartbeatMs;
            this.timeoutMs = timeoutMs;
            this.connectTimeoutMs = connectTimeoutMs;
        }

        // Empieza a escuchar en todas las interfaces. Devuelve false si el puerto no está
        // disponible; en ese caso ya hay un evento Disconnected con el motivo.
        public bool Host(int port = DefaultPort)
        {
            Begin(NetStatus.Listening);
            IsHost = true;
            try
            {
                listener = new TcpListener(IPAddress.Any, port);
                listener.Start(1);
                Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            }
            catch (SocketException e)
            {
                Fail($"No se pudo abrir el puerto {port}: {e.Message}");
                return false;
            }
            StartThread(AcceptRival, "Raulette red: espera");
            return true;
        }

        // Conecta en segundo plano. El resultado llega como Connected o Disconnected.
        public void Connect(string address, int port = DefaultPort)
        {
            Begin(NetStatus.Connecting);
            IsHost = false;
            Port = port;
            RemoteAddress = address;
            StartThread(() => ConnectToHost(address, port), "Raulette red: conexión");
        }

        // Envía un mensaje del juego. Falso si no hay conexión o el mensaje no es válido
        // (vacío, con saltos de línea, demasiado largo o reservado por el protocolo).
        public bool Send(string line)
        {
            if (status != NetStatus.Connected || !IsValidMessage(line)) return false;
            return SendRaw(line);
        }

        public static bool IsValidMessage(string line) =>
            !string.IsNullOrEmpty(line) && line.Length <= MaxLineLength &&
            line.IndexOf('\n') < 0 && line.IndexOf('\r') < 0 &&
            line != Ping && !line.StartsWith(HelloPrefix, StringComparison.Ordinal);

        // Hilo principal: saca el siguiente evento, en el orden en que ocurrió.
        public bool Poll(out NetEvent next) => inbox.TryDequeue(out next);

        // Cierre local. El rival recibe Disconnected; aquí no se genera ningún evento más.
        public void Dispose()
        {
            if (Interlocked.Exchange(ref closed, 1) == 1) return;
            status = NetStatus.Closed;
            Teardown();
        }

        // ---------------- Hilos de red ----------------

        private void Begin(NetStatus next)
        {
            if (status != NetStatus.Idle)
                throw new InvalidOperationException("Cada NetSession solo se usa una vez; crea otra para reconectar.");
            status = next;
        }

        private static void StartThread(ThreadStart body, string name) =>
            new Thread(body) { IsBackground = true, Name = name }.Start();

        private void AcceptRival()
        {
            TcpClient accepted;
            try { accepted = listener.AcceptTcpClient(); }
            catch (Exception e) when (e is SocketException || e is ObjectDisposedException || e is InvalidOperationException)
            {
                Fail("Se dejó de esperar al rival.");
                return;
            }
            // Solo hay un rival: no se aceptan más conexiones.
            try { listener.Stop(); } catch (SocketException) { }
            RemoteAddress = (accepted.Client.RemoteEndPoint as IPEndPoint)?.Address.ToString();
            Run(accepted);
        }

        private void ConnectToHost(string address, int port)
        {
            var candidate = new TcpClient();
            try
            {
                var attempt = candidate.ConnectAsync(address, port);
                if (!attempt.Wait(connectTimeoutMs))
                {
                    candidate.Close();
                    Fail($"{address}:{port} no responde.");
                    return;
                }
            }
            catch (Exception e)
            {
                candidate.Close();
                var cause = e is AggregateException aggregate && aggregate.InnerException != null ? aggregate.InnerException : e;
                Fail($"No se pudo conectar a {address}:{port}: {cause.Message}");
                return;
            }
            Run(candidate);
        }

        // Saludo, latido y lectura. Se ejecuta en el hilo que ha abierto la conexión.
        private void Run(TcpClient connected)
        {
            try
            {
                connected.NoDelay = true;
                connected.SendTimeout = timeoutMs;
                var stream = connected.GetStream();
                lock (writeLock)
                {
                    client = connected;
                    writer = new StreamWriter(stream, Utf8) { NewLine = "\n", AutoFlush = true };
                }
                // Dispose puede haber llegado mientras se conectaba.
                if (Volatile.Read(ref closed) == 1) { connected.Close(); return; }
                Touch(ref lastReceivedMs);
                SendRaw(HelloPrefix + ProtocolVersion);
                heartbeat = new Timer(_ => Beat(), null, heartbeatMs, heartbeatMs);
                // Si se cerró justo antes de crear el temporizador, Teardown no lo vio.
                if (Volatile.Read(ref closed) == 1) { heartbeat.Dispose(); return; }
                ReadLines(new StreamReader(stream, Utf8, false));
            }
            catch (Exception e) when (e is IOException || e is SocketException || e is ObjectDisposedException || e is InvalidOperationException)
            {
                Fail("Conexión perdida con el rival.");
            }
        }

        private void ReadLines(StreamReader reader)
        {
            bool greeted = false;
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                Touch(ref lastReceivedMs);
                if (line.Length > MaxLineLength) { Fail("El rival envió un mensaje no válido."); return; }
                if (!greeted)
                {
                    if (line != HelloPrefix + ProtocolVersion)
                    {
                        Fail(line.StartsWith(HelloPrefix, StringComparison.Ordinal)
                            ? "El rival usa otra versión del juego."
                            : "Al otro lado no hay una partida de Raulette.");
                        return;
                    }
                    greeted = true;
                    if (Volatile.Read(ref closed) == 1) return;
                    status = NetStatus.Connected;
                    inbox.Enqueue(new NetEvent(NetEventKind.Connected, RemoteAddress));
                    continue;
                }
                if (line == Ping) continue;
                inbox.Enqueue(new NetEvent(NetEventKind.Line, line));
            }
            Fail("El rival ha cerrado la partida.");
        }

        private void Beat()
        {
            if (Volatile.Read(ref closed) == 1) return;
            long now = clock.ElapsedMilliseconds;
            if (now - Interlocked.Read(ref lastReceivedMs) > timeoutMs) { Fail("El rival no responde."); return; }
            if (now - Interlocked.Read(ref lastSentMs) >= heartbeatMs) SendRaw(Ping);
        }

        private bool SendRaw(string line)
        {
            try
            {
                lock (writeLock)
                {
                    if (writer == null || Volatile.Read(ref closed) == 1) return false;
                    writer.WriteLine(line);
                }
                Touch(ref lastSentMs);
                return true;
            }
            catch (Exception e) when (e is IOException || e is SocketException || e is ObjectDisposedException || e is InvalidOperationException)
            {
                Fail("Conexión perdida con el rival.");
                return false;
            }
        }

        private void Touch(ref long stamp) => Interlocked.Exchange(ref stamp, clock.ElapsedMilliseconds);

        // Primer fallo gana: un solo Disconnected por sesión, y nunca después de Dispose.
        private void Fail(string reason)
        {
            if (Interlocked.Exchange(ref closed, 1) == 1) return;
            status = NetStatus.Closed;
            inbox.Enqueue(new NetEvent(NetEventKind.Disconnected, reason));
            Teardown();
        }

        private void Teardown()
        {
            heartbeat?.Dispose();
            try { listener?.Stop(); } catch (SocketException) { }
            lock (writeLock)
            {
                try { client?.Close(); } catch (SocketException) { }
                writer = null;
            }
        }

        // ---------------- Utilidades para el menú de red ----------------

        // Direcciones IPv4 de este ordenador para enseñarlas al crear partida (sin loopback).
        public static string[] LocalAddresses()
        {
            var found = new List<string>();
            try
            {
                foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.OperationalStatus != OperationalStatus.Up ||
                        adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var unicast in adapter.GetIPProperties().UnicastAddresses)
                        if (unicast.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(unicast.Address))
                            found.Add(unicast.Address.ToString());
                }
            }
            catch (Exception e) when (e is NetworkInformationException || e is PlatformNotSupportedException)
            {
                foreach (var address in Dns.GetHostAddresses(Dns.GetHostName()))
                    if (address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address))
                        found.Add(address.ToString());
            }
            return found.ToArray();
        }

        // Interpreta lo que el jugador escribe en «Unirse»: "192.168.1.20" o "192.168.1.20:7777".
        public static bool TryParseAddress(string text, out string host, out int port)
        {
            host = null;
            port = DefaultPort;
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim();
            int colon = text.LastIndexOf(':');
            if (colon >= 0 && text.IndexOf(':') == colon)
            {
                if (!int.TryParse(text.Substring(colon + 1), out port) || port < 1 || port > 65535) return false;
                text = text.Substring(0, colon);
            }
            if (text.Length == 0 || text.IndexOf(' ') >= 0) return false;
            host = text;
            return true;
        }
    }
}
