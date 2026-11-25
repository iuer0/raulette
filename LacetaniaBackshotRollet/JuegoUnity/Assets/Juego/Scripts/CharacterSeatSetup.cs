using System;
using UnityEngine;

namespace Lacetania.Roulette
{
    // Scene bindings are separate from portraits, so new models can be added to the catalogue.
    public sealed class CharacterSeatSetup : MonoBehaviour
    {
        [Serializable]
        public sealed class SceneCharacter
        {
            public string id;
            public RaulAnimation actor;
            public Transform firstPersonArms;
            public Transform[] contacts = Array.Empty<Transform>();
        }
        public SceneCharacter[] available = Array.Empty<SceneCharacter>();
        private bool applied;

        public void Apply(TableView view)
        {
            if (applied || available.Length < 2) return;
            applied = true;
            var first = Array.Find(available, entry => entry.id == CharacterSession.PlayerOne);
            var second = Array.Find(available, entry => entry.id == CharacterSession.PlayerTwo);
            if (first == null || second == null || first == second)
                throw new InvalidOperationException("La selección de personajes no tiene modelos válidos para ambos asientos.");
            var selected = new[] { first, second };
            var oldActors = new[] { view.guille, view.raul };
            var seatPositions = new[] { oldActors[0].transform.position, oldActors[1].transform.position };
            var chairs = new Transform[2];
            var devices = new DefibrillatorSequence[2];
            var contacts = new Transform[2][];
            for (int seat = 0; seat < 2; seat++)
            {
                var effect = oldActors[seat].GetComponent<PlayerHitEffect>();
                chairs[seat] = effect.chair;
                devices[seat] = effect.defibrillator;
                var ownDevice = selected[seat].actor.GetComponent<PlayerHitEffect>().defibrillator;
                contacts[seat] = selected[seat].contacts.Length == 2 ? selected[seat].contacts : ownDevice.contacts;
            }
            var arms = new Transform[2];
            for (int seat = 0; seat < 2; seat++)
            {
                var entry = selected[seat];
                var actor = entry.actor;
                Vector3 oldPosition = actor.transform.position;
                Vector3 facing = Vector3.ProjectOnPlane(actor.model.forward, Vector3.up).normalized;
                Quaternion turn = Quaternion.AngleAxis(Vector3.SignedAngle(facing,
                    seat == 0 ? Vector3.forward : Vector3.back, Vector3.up), Vector3.up);
                if (entry.firstPersonArms != null)
                {
                    entry.firstPersonArms.SetPositionAndRotation(seatPositions[seat] +
                        turn * (entry.firstPersonArms.position - oldPosition), turn * entry.firstPersonArms.rotation);
                    arms[seat] = entry.firstPersonArms;
                }
                actor.transform.SetPositionAndRotation(seatPositions[seat], turn * actor.transform.rotation);
                foreach (var hotspot in actor.GetComponentsInChildren<WorldHotspot>(true))
                    hotspot.owner = seat;
                var effect = actor.GetComponent<PlayerHitEffect>();
                effect.chair = chairs[seat];
                effect.defibrillator = devices[seat];
                devices[seat].character = actor;
                devices[seat].contacts = contacts[seat];
                view.players[seat] = actor.transform;
            }
            view.guille = first.actor;
            view.raul = second.actor;
            view.firstPersonArms = arms[0];
            view.firstPersonRaulArms = arms[1];
            first.actor.opponent = second.actor.transform;
            second.actor.opponent = first.actor.transform;
            first.actor.gameObject.SetActive(true);
            second.actor.gameObject.SetActive(true);
            foreach (var entry in available)
                if (entry.actor != null && entry != first && entry != second)
                {
                    foreach (var hotspot in entry.actor.GetComponentsInChildren<WorldHotspot>(true))
                        hotspot.owner = -1;
                    entry.actor.gameObject.SetActive(false);
                    if (entry.firstPersonArms != null) entry.firstPersonArms.gameObject.SetActive(false);
                }
        }
    }
}
