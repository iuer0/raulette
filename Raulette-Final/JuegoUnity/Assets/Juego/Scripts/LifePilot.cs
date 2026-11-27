using UnityEngine;

namespace Lacetania.Roulette
{
    // A repaired circuit can light up again; the lens is replaced only for a new match.
    public sealed class LifePilot : MonoBehaviour
    {
        public Renderer lens;
        public GameObject brokenGlass;
        public Material lit;
        public Material unlit;

        private bool powered;
        private bool cracked;

        public void ResetPilot()
        {
            cracked = false;
            Display(false);
        }

        public void SetPowered(bool on)
        {
            if (powered && !on) cracked = true;
            Display(on);
        }

        private void Display(bool on)
        {
            powered = on;
            if (brokenGlass.activeSelf != cracked) brokenGlass.SetActive(cracked);
            var material = on ? lit : unlit;
            if (lens.sharedMaterial != material) lens.sharedMaterial = material;
        }
    }
}
