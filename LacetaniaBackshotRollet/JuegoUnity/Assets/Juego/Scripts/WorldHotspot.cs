using UnityEngine;

namespace Lacetania.Roulette
{
    // Los objetos de la mesa se seleccionan con un raycast; no son botones de interfaz.
    public sealed class WorldHotspot : MonoBehaviour
    {
        public enum Role { Gun, Body, SelfTarget, Item }
        public Role role;
        public int owner;
        public int index;
        public Transform modelAnchor;
        [HideInInspector] public GameObject modelInstance;
    }
}
