#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace Lacetania.Roulette
{
    // PvP en red (Docs/PVP.md, paso 4): dos pantallas de selección reales, cada una con su
    // NetLink, conectadas por TCP. Prueba el empate (los dos eligen el mismo personaje a la
    // vez), que los dos acaben con el mismo par en CharacterSession, la desconexión del rival
    // y volver atrás. Ambas se dibujan cada fotograma. Se lanza con NetPlayModeQA.RunLobby.
    public sealed class NetLobbyProbe : MonoBehaviour
    {
        public const string Flag = "NetLobbyQA";
        private CharacterRoster roster;
        private CharacterSelection hostSelection, guestSelection;
        private int draws;
        private bool finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            DontDestroyOnLoad(new GameObject("Net_Lobby_Probe").AddComponent<NetLobbyProbe>().gameObject);
        }

        private void Awake() => Application.logMessageReceived += OnLog;
        private void OnDestroy() => Application.logMessageReceived -= OnLog;

        private void OnLog(string message, string trace, LogType type)
        {
            if (!finished && (type == LogType.Error || type == LogType.Exception)) Fail(message + "\n" + trace);
        }

        private void Fail(string message)
        {
            if (finished) return;
            finished = true;
            Debug.Log("[NetLobbyQA] FAILED: " + message);
            UnityEditor.EditorApplication.Exit(1);
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("[NetLobbyQA] " + message);
        }

        private void OnGUI()
        {
            var screen = new Rect(-640, -360, 1280, 720);
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width * .5f, Screen.height * .5f), Quaternion.identity, Vector3.one);
            if (hostSelection != null && hostSelection.Visible) { hostSelection.Draw(screen); draws++; }
            if (guestSelection != null && guestSelection.Visible) { guestSelection.Draw(screen); draws++; }
            GUI.matrix = matrix;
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
            Check(roster != null && roster.characters.Length >= 2, "Catálogo de personajes vacío");
            string first = roster.characters[0].id, second = roster.characters[1].id;

            // 1. Empate: los dos confirman el mismo personaje a la vez.
            NetLink host = null, guest = null;
            bool hostDone = false, guestDone = false;
            yield return OpenPair(l => host = l, l => guest = l, () => hostDone = true, () => guestDone = true);
            Check(hostSelection.Player == 0 && guestSelection.Player == 1, "Cada uno no tiene su panel");
            hostSelection.Select(0); guestSelection.Select(0);
            Check(hostSelection.Confirm() && guestSelection.Confirm(), "Confirmación inicial rechazada");
            Check(!hostSelection.CanChoose(1) && !guestSelection.CanChoose(1), "Se pudo cambiar tras confirmar");
            yield return Until(() => guestSelection.NetMessage.Contains("YA ES DE J1"), "aviso de personaje ocupado al cliente");
            Check(!guestSelection.CanChoose(0) && guestSelection.CanChoose(1), "El cliente no quedó libre para elegir otro");
            Check(hostSelection.Visible && !hostDone && host.LocalChoice == first, "El host perdió su elección");
            yield return new WaitForSecondsRealtime(.3f);
            guestSelection.Select(1);
            Check(guestSelection.Confirm(), "El cliente no pudo confirmar otro personaje");
            yield return Until(() => hostDone && guestDone, "selección completa en los dos");
            Check(!hostSelection.Visible && !guestSelection.Visible, "La selección siguió abierta");
            Check(CharacterSession.PlayerOne == first && CharacterSession.PlayerTwo == second, "CharacterSession no tiene el par acordado");
            Check(host.ChoiceFor(0) == guest.ChoiceFor(0) && host.ChoiceFor(1) == guest.ChoiceFor(1), "Los dos lados acordaron pares distintos");
            host.Dispose(); guest.Dispose();

            // 2. Elección normal al revés (el cliente primero) y el host ve ocupado lo del cliente.
            hostDone = guestDone = false;
            yield return OpenPair(l => host = l, l => guest = l, () => hostDone = true, () => guestDone = true);
            guestSelection.Select(0);
            Check(guestSelection.Confirm(), "El cliente no pudo confirmar");
            yield return Until(() => !hostSelection.CanChoose(0), "personaje del cliente bloqueado en el host");
            hostSelection.Select(1);
            Check(hostSelection.Confirm(), "El host no pudo confirmar");
            yield return Until(() => hostDone && guestDone, "segunda selección completa");
            Check(CharacterSession.PlayerOne == second && CharacterSession.PlayerTwo == first, "Asientos invertidos en CharacterSession");
            host.Dispose(); guest.Dispose();

            // 3. El rival se va mientras eliges: la selección se cierra con el motivo.
            bool hostCancelled = false;
            yield return OpenPair(l => host = l, l => guest = l, () => Check(false, "Completada sin rival"), () => { },
                () => hostCancelled = true);
            guest.Dispose();
            yield return Until(() => hostCancelled, "cierre por desconexión");
            Check(!hostSelection.Visible && hostSelection.LostReason != null && hostSelection.LostReason.Contains("cerrado"),
                  "Motivo de cierre: " + hostSelection.LostReason);
            host.Dispose();

            // 4. Volver atrás en red sale de la selección (quien la abrió cierra la conexión).
            bool guestCancelled = false;
            yield return OpenPair(l => host = l, l => guest = l, () => { }, () => { }, null, () => guestCancelled = true);
            guestSelection.Back();
            Check(guestCancelled && !guestSelection.Visible && guestSelection.LostReason == null, "Atrás no cerró la selección en red");
            host.Dispose(); guest.Dispose();

            // 5. La selección local sigue igual después de usar la de red.
            var local = new CharacterSelection(roster);
            local.Open();
            Check(!local.Networked && local.Player == 0 && local.CanChoose(0), "La selección local heredó el modo red");

            finished = true;
            Debug.Log($"[NetLobbyQA] PASS: empate resuelto a favor del host, par idéntico en los dos lados, " +
                      $"orden inverso, desconexión, atrás y selección local intacta ({draws} dibujados).");
            UnityEditor.EditorApplication.Exit(0);
        }

        private IEnumerator OpenPair(Action<NetLink> setHost, Action<NetLink> setGuest, Action hostCompleted,
            Action guestCompleted, Action hostCancelled = null, Action guestCancelled = null)
        {
            var host = NetLink.Host(0);
            var guest = NetLink.Join("127.0.0.1", host.Session.Port);
            setHost(host); setGuest(guest);
            yield return Until(() => { host.Pump(); guest.Pump(); return host.Ready && guest.Ready; }, "conexión");
            hostSelection = new CharacterSelection(roster) { Completed = hostCompleted, Cancelled = hostCancelled ?? (() => { }) };
            guestSelection = new CharacterSelection(roster) { Completed = guestCompleted, Cancelled = guestCancelled ?? (() => { }) };
            hostSelection.OpenNetwork(host);
            guestSelection.OpenNetwork(guest);
            Check(hostSelection.Networked && guestSelection.Networked, "No quedó en modo red");
            yield return new WaitForSecondsRealtime(.3f);
        }

        // Cada fotograma se llama a ReadInput como hace MenuConnection (sin teclado ni ratón
        // en batchmode, solo recibe la red).
        private IEnumerator Until(Func<bool> condition, string name)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (true)
            {
                hostSelection?.ReadInput();
                guestSelection?.ReadInput();
                if (condition()) yield break;
                if (Time.realtimeSinceStartup > deadline) Check(false, "Tiempo agotado: " + name);
                yield return null;
            }
        }
    }
}
#endif
