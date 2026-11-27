using System;
using UnityEngine;

namespace Lacetania.Roulette
{
    [CreateAssetMenu(menuName = "Raulette/Personajes")]
    public sealed class CharacterRoster : ScriptableObject
    {
        [Serializable]
        public sealed class Character
        {
            public string id;
            public string displayName;
            public Texture2D portrait;
        }

        public Character[] characters = Array.Empty<Character>();
        public static CharacterRoster Load() => Resources.Load<CharacterRoster>("CharacterRoster");
        public Character Find(string id) => Array.Find(characters, entry => entry.id == id);
        public bool ValidPair(string first, string second) => first != second && Find(first) != null && Find(second) != null;
    }

    public static class CharacterSession
    {
        public static string PlayerOne { get; private set; } = "guille";
        public static string PlayerTwo { get; private set; } = "raul";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            PlayerOne = "guille";
            PlayerTwo = "raul";
        }

        public static bool Choose(CharacterRoster roster, string first, string second)
        {
            if (roster == null || !roster.ValidPair(first, second)) return false;
            PlayerOne = first;
            PlayerTwo = second;
            return true;
        }

        public static string NameForSeat(int seat)
        {
            var roster = CharacterRoster.Load();
            var entry = roster != null ? roster.Find(seat == 0 ? PlayerOne : PlayerTwo) : null;
            return entry != null ? entry.displayName : seat == 0 ? "Guille" : "Raúl";
        }
    }
}
