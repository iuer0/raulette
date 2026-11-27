using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Lacetania.Roulette;
using UnityEditor;
using UnityEngine;

namespace Lacetania.Editor
{
    internal static class JoanRamonRegistration
    {
        public static void Configure(TableView view, CharacterSeatSetup setup, CharacterRoster roster)
        {
            const string folder = "Assets/Juego/Models/Personajes/JoanRamon/";
            if (!File.Exists(folder + "JoanRamon_Final.fbx")) return;
            var entries = new List<CharacterSeatSetup.SceneCharacter>(setup.available);
            if (!entries.Any(entry => entry.id == "joan_ramon"))
            {
                var root = JoanRamonImport.Create();
                var actor = root.GetComponent<RaulAnimation>();
                root.name = "Joan_Ramon_Final";
                var arms = JoanRamonImport.CreateFirstPersonArms(root);
                var source = view.guille;
                var flash = UnityEngine.Object.Instantiate(source.flash.gameObject, root, false);
                flash.name = "Fogonazo_JoanRamon";
                actor.flash = flash.transform;
                actor.flashLight = flash.GetComponent<Light>();
                flash.GetComponent<MuzzleParticles>().burstLight = actor.flashLight;
                actor.SetFlash(false);
                var hit = root.gameObject.AddComponent<PlayerHitEffect>();
                hit.sparkMaterial = source.GetComponent<PlayerHitEffect>().sparkMaterial;
                hit.chair = source.GetComponent<PlayerHitEffect>().chair;
                hit.defibrillator = source.GetComponent<PlayerHitEffect>().defibrillator;
                var hotspot = root.gameObject.AddComponent<WorldHotspot>();
                hotspot.role = WorldHotspot.Role.Body;
                var contacts = Contacts(actor, hit.defibrillator);
                entries.Add(new CharacterSeatSetup.SceneCharacter {
                    id = "joan_ramon", actor = actor, firstPersonArms = arms, contacts = contacts
                });
                root.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, folder + "JoanRamon_Final.prefab");
            }
            setup.available = entries.ToArray();
            if (roster.Find("joan_ramon") == null)
            {
                var characters = new List<CharacterRoster.Character>(roster.characters);
                characters.Add(new CharacterRoster.Character { id = "joan_ramon", displayName = "Joan Ramon" });
                roster.characters = characters.ToArray();
            }
        }

        private static Transform[] Contacts(RaulAnimation actor, DefibrillatorSequence device)
        {
            actor.Sample(1);
            var skin = actor.model.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh = new Mesh();
            skin.BakeMesh(mesh);
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = skin.transform.position + skin.transform.rotation * vertices[i];
            var chest = actor.model.GetComponentsInChildren<Transform>().First(t => t.name == "DEF-spine.003");
            var contacts = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var contact = new GameObject("Contacto_torax_JoanRamon_" + i).transform;
                contact.SetParent(chest);
                Vector3 side = (actor.rightUpperArm.position - actor.leftUpperArm.position).normalized;
                Vector3 aim = actor.head.position - Vector3.up * (i == 0 ? .11f : .24f) + side * (i == 0 ? -.09f : .09f);
                Vector3 forward = actor.model.forward;
                Vector3 surface = CinematicEffects.FindSurface(new Ray(aim + forward * .8f, -forward), vertices, mesh.triangles);
                float thickness = device.paddles[i].GetComponentInChildren<Renderer>().bounds.extents.y;
                contact.SetPositionAndRotation(surface + forward * thickness, Quaternion.LookRotation(forward));
                contacts[i] = contact;
            }
            UnityEngine.Object.DestroyImmediate(mesh);
            return contacts;
        }
    }
}
