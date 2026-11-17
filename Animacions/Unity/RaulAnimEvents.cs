// Lacetania Backshot Rollet · Receptor dels animation events de les animacions del Raül.
// Posa'l al mateix GameObject que l'Animator (l'arrel de l'FBX al prefab o a l'escena).
// Events: CLIC1, CLIC2 i TIRADA (Raul_Emmanillat), DISPAR (Raul_Disparar)... Els noms surten dels
// marcadors de la línia de temps de Blender (veure Animacions/exportar_unity.py).
using System;
using UnityEngine;
using UnityEngine.Events;

namespace Lacetania.Animacions
{
    public sealed class RaulAnimEvents : MonoBehaviour
    {
        [Serializable]
        public sealed class StringEvent : UnityEvent<string> { }

        [Tooltip("Es crida amb el nom del marcador (p. ex. \"CLIC1\"): connecta-hi el so o la lògica de joc.")]
        public StringEvent onEvent = new StringEvent();

        /// <summary>El mateix que onEvent, per subscriure's des de codi.</summary>
        public event Action<string> Fired;

        // La crida l'Animator (AnimationEvent.functionName = "OnAnimEvent").
        public void OnAnimEvent(string name)
        {
            Fired?.Invoke(name);
            onEvent.Invoke(name);
        }
    }
}
