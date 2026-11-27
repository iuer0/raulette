using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lacetania.Roulette
{
    public enum Shell { Blank, Live }
    public enum ItemKind { Adrenalina, Bebida, Esposas, Lupa, Pildoras, Telefono, Porro }

    [Serializable]
    public class Contestant
    {
        public int health;
        public int maxHealth;
        public int roundWins;
        public readonly List<ItemKind> items = new List<ItemKind>();
    }

    // Estado puro de la partida. La interfaz y los efectos visuales nunca deciden el resultado.
    public sealed class MatchState
    {
        public readonly Contestant[] players = { new Contestant(), new Contestant() };
        public readonly List<Shell> magazine = new List<Shell>();
        public int currentPlayer;
        public int round = 1;
        public int loadNumber;
        public int liveLoaded;
        public int blankLoaded;
        public int winner = -1;
        public bool awaitingReload;
        public bool awaitingNextRound;
        public bool[] skipNext = new bool[2];
        public bool cuffUsedThisTurn;
        public string message = "";
        public Shell? lastShell;
        public int lastTarget = -1;
        public bool lastDamage;

        public int Other => 1 - currentPlayer;
        public bool MatchOver => winner >= 0;
        public bool CanAct => !MatchOver && !awaitingReload && !awaitingNextRound && magazine.Count > 0;

        public void StartMatch()
        {
            round = 1; loadNumber = 0; winner = -1; currentPlayer = 0;
            players[0].roundWins = players[1].roundWins = 0;
            BeginRound();
        }

        public void BeginRound()
        {
            awaitingNextRound = false;
            int hp = round == 1 ? 2 : round == 2 ? 4 : 6;
            foreach (var p in players) { p.maxHealth = hp; p.health = hp; p.items.Clear(); }
            skipNext[0] = skipNext[1] = false;
            currentPlayer = (round - 1) % 2;
            cuffUsedThisTurn = false;
            LoadMagazine();
            message = $"RONDA {round}: cada jugador empieza con {hp} vidas.";
        }

        public void LoadMagazine()
        {
            magazine.Clear();
            if (UnityEngine.Random.value < .15f)
            {
                liveLoaded = UnityEngine.Random.Range(0, 2) == 0 ? 2 : 4;
                blankLoaded = 6 - liveLoaded;
            }
            else
            {
                liveLoaded = UnityEngine.Random.Range(1, 5);
                blankLoaded = liveLoaded;
            }
            for (int i = 0; i < liveLoaded; i++) magazine.Add(Shell.Live);
            for (int i = 0; i < blankLoaded; i++) magazine.Add(Shell.Blank);
            for (int i = magazine.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (magazine[i], magazine[j]) = (magazine[j], magazine[i]);
            }
            loadNumber++;
            awaitingReload = false;
            if (round > 1)
                for (int p = 0; p < 2; p++)
                    for (int i = 0; i < 2 && players[p].items.Count < 8; i++)
                        // Keep legacy enum values stable; adrenaline is retired.
                        players[p].items.Add((ItemKind)UnityEngine.Random.Range(1, 7));
            message = $"RECARGA: {liveLoaded} reales y {blankLoaded} de fogueo. Orden desconocido.";
        }

        public bool Shoot(bool atSelf)
        {
            if (!CanAct) return false;
            int target = atSelf ? currentPlayer : Other;
            Shell shell = magazine[0]; magazine.RemoveAt(0);
            lastShell = shell; lastTarget = target; lastDamage = shell == Shell.Live;
            if (lastDamage) players[target].health = Mathf.Max(0, players[target].health - 1);
            message = $"Jugador {currentPlayer + 1} dispara a jugador {target + 1}: " +
                      (lastDamage ? "¡BALA REAL! Pierde 1 vida." : "FOGUEO. Nadie pierde vida.");
            if (players[target].health == 0) { EndRound(currentPlayer == target ? Other : currentPlayer); return true; }
            // Un fogueo a uno mismo conserva el turno; los demás disparos lo ceden.
            if (!atSelf || lastDamage) PassTurn();
            CheckReload();
            return true;
        }

        private void CheckReload()
        {
            // A charge ends as soon as it contains no live rounds, even when
            // blank rounds are still physically left in the magazine.
            awaitingReload=!magazine.Contains(Shell.Live);
        }

        public void PassTurn()
        {
            int next = Other;
            if (skipNext[next])
            {
                skipNext[next] = false;
                message += $" Las esposas impiden el turno del jugador {next + 1}.";
            }
            else currentPlayer = next;
            cuffUsedThisTurn = false;
        }

        public bool UseItem(int owner, int index)
        {
            if (!CanAct || owner < 0 || owner > 1 || index < 0 || index >= players[owner].items.Count) return false;
            ItemKind kind = players[owner].items[index];
            if (kind == ItemKind.Adrenalina) return false;
            if (kind == ItemKind.Esposas && cuffUsedThisTurn) return false;
            if (kind == ItemKind.Telefono && magazine.Count < 2) return false;
            if (kind == ItemKind.Porro && players[currentPlayer].health >= players[currentPlayer].maxHealth) return false;
            players[owner].items.RemoveAt(index);
            switch (kind)
            {
                case ItemKind.Bebida:
                    var ejected = magazine[0]; magazine.RemoveAt(0);
                    message = $"Jugador {currentPlayer + 1} expulsa una bala: " + (ejected == Shell.Live ? "REAL." : "FOGUEO.");
                    CheckReload();
                    break;
                case ItemKind.Esposas:
                    skipNext[Other] = true; cuffUsedThisTurn = true;
                    message = $"Jugador {Other + 1} perderá su próximo turno.";
                    break;
                case ItemKind.Lupa:
                    message = "La bala actual es " + (magazine[0] == Shell.Live ? "REAL." : "DE FOGUEO.");
                    break;
                case ItemKind.Pildoras:
                    bool heal = UnityEngine.Random.value < .5f;
                    if (heal) players[currentPlayer].health = Mathf.Min(players[currentPlayer].maxHealth, players[currentPlayer].health + 2);
                    else players[currentPlayer].health = Mathf.Max(0, players[currentPlayer].health - 1);
                    message = heal ? "Las píldoras recuperan hasta 2 vidas." : "Las píldoras fallan: pierdes 1 vida.";
                    if (players[currentPlayer].health == 0) EndRound(Other);
                    break;
                case ItemKind.Telefono:
                    int future = UnityEngine.Random.Range(1, magazine.Count);
                    message = $"Teléfono: la bala número {future + 1} desde ahora es " + (magazine[future] == Shell.Live ? "REAL." : "DE FOGUEO.");
                    break;
                case ItemKind.Porro:
                    players[currentPlayer].health = Mathf.Min(players[currentPlayer].maxHealth, players[currentPlayer].health + 1);
                    message = "El cigarrillo recupera 1 vida.";
                    break;
            }
            return true;
        }

        public bool StealAndUse(int index)
        {
            if (!CanAct || index < 0 || index >= players[Other].items.Count) return false;
            var stolen = players[Other].items[index];
            if (stolen == ItemKind.Adrenalina || stolen == ItemKind.Esposas && cuffUsedThisTurn ||
                stolen == ItemKind.Telefono && magazine.Count < 2 ||
                stolen == ItemKind.Porro && players[currentPlayer].health >= players[currentPlayer].maxHealth) return false;
            int adrenaline = players[currentPlayer].items.IndexOf(ItemKind.Adrenalina);
            if (adrenaline < 0) return false;
            players[currentPlayer].items.RemoveAt(adrenaline);
            bool result = UseItem(Other, index);
            message = "Adrenalina: " + message;
            return result;
        }

        private void EndRound(int victor)
        {
            players[victor].roundWins++;
            awaitingReload = false;
            if (players[victor].roundWins >= 2 || round == 3)
            {
                winner = victor;
                message += $" Jugador {victor + 1} gana la partida.";
            }
            else
            {
                awaitingNextRound = true;
                message += $" Jugador {victor + 1} gana la ronda {round}.";
                round++;
            }
        }
    }
}
