using System.Collections;
using UnityEngine;

namespace Lacetania.Roulette
{
    public sealed class DefibrillatorSequence : MonoBehaviour
    {
        public RaulAnimation character;
        public Transform[] paddles, sockets, contacts;
        public LineRenderer[] leads;
        public Renderer[] storedCables;
        public Light chargeLight;
        public Material sparkMaterial;
        public GameAudio audioManager;
        public TableCameraRig cameraRig;
        public Renderer screen;
        public int screenMaterial;
        public bool InContact { get; private set; }
        public bool Discharging { get; private set; }
        private Vector3[] homes;
        private Quaternion[] rotations;
        private ParticleSystem[] sparks;
        private MaterialPropertyBlock block;
        private Vector3 chargeHome;
        private Renderer[] paddleRenderers;

        private void Awake()
        {
            homes = new Vector3[paddles.Length];
            rotations = new Quaternion[paddles.Length];
            sparks = new ParticleSystem[paddles.Length];
            block = new MaterialPropertyBlock();
            paddleRenderers = new Renderer[paddles.Length];
            chargeHome = chargeLight.transform.position;
            for (int i = 0; i < paddles.Length; i++)
            {
                homes[i] = paddles[i].position;
                rotations[i] = paddles[i].rotation;
                paddleRenderers[i] = paddles[i].GetComponentInChildren<Renderer>();
                var obj = new GameObject("Chispas_contacto");
                obj.transform.SetParent(transform, false);
                var system = obj.AddComponent<ParticleSystem>();
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = system.main;
                main.loop = false;
                main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(.07f, .18f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(.07f, .3f);
                main.startSize = .004f;
                main.maxParticles = 16;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startColor = new Color(.45f, .83f, 1f);
                var emission = system.emission;
                emission.enabled = false;
                var shape = system.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = .012f;
                system.GetComponent<ParticleSystemRenderer>().sharedMaterial = sparkMaterial;
                sparks[i] = system;
            }
        }

        public void ResetSequence()
        {
            StopAllCoroutines();
            InContact = Discharging = false;
            if (homes == null) return;
            for (int i = 0; i < paddles.Length; i++)
            {
                paddles[i].SetPositionAndRotation(homes[i], rotations[i]);
                leads[i].enabled = false;
                sparks[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            foreach (var cable in storedCables) cable.enabled = true;
            chargeLight.transform.position = chargeHome;
            SetCharge(.04f);
        }

        public IEnumerator Deploy()
        {
            if (cameraRig != null) cameraRig.FocusDischarge(character);
            foreach (var cable in storedCables) cable.enabled = false;
            foreach (var lead in leads) lead.enabled = true;
            for (float elapsed = 0; elapsed < .32f; elapsed += Time.deltaTime)
            {
                PositionPaddles(Mathf.SmoothStep(0, 1, elapsed / .32f));
                SetCharge(Mathf.Lerp(.04f, .35f, elapsed / .32f));
                yield return null;
            }
            InContact = true;
            PositionPaddles(1);
            for (float elapsed = 0; elapsed < .14f; elapsed += Time.deltaTime)
            {
                PositionPaddles(1);
                SetCharge(.35f);
                yield return null;
            }
        }

        public void BeginDischarge()
        {
            Discharging = true;
            if (audioManager != null) audioManager.Discharge();
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i].transform.position = paddles[i].position;
                sparks[i].Play();
                sparks[i].Emit(9);
            }
        }

        public void HoldContact(float pulse)
        {
            PositionPaddles(1);
            SetCharge(.12f + pulse * 1.2f);
        }

        public IEnumerator Retract()
        {
            Discharging = InContact = false;
            for (float elapsed = 0; elapsed < .28f; elapsed += Time.deltaTime)
            {
                PositionPaddles(1f - Mathf.SmoothStep(0, 1, elapsed / .28f));
                SetCharge(.12f);
                yield return null;
            }
            ResetSequence();
        }

        private void PositionPaddles(float weight)
        {
            for (int i = 0; i < paddles.Length; i++)
            {
                Vector3 contact = contacts[i].position;
                Quaternion pressed = Quaternion.FromToRotation(Vector3.down, -contacts[i].forward) * rotations[i];
                Vector3 arc = Vector3.up * (Mathf.Sin(weight * Mathf.PI) * .12f);
                paddles[i].SetPositionAndRotation(Vector3.Lerp(homes[i], contact, weight) + arc,
                    Quaternion.Slerp(rotations[i], pressed, weight));
                for (int point = 0; point < leads[i].positionCount; point++)
                {
                    float t = point / (float)(leads[i].positionCount - 1);
                    leads[i].SetPosition(point, Vector3.Lerp(sockets[i].position, paddles[i].position, t) +
                        Vector3.down * (Mathf.Sin(Mathf.PI * t) * .09f));
                }
            }
        }

        private void SetCharge(float strength)
        {
            chargeLight.intensity = strength;
            if (InContact) chargeLight.transform.position = (paddles[0].position + paddles[1].position) * .5f + character.model.forward * .07f;
            screen.GetPropertyBlock(block, screenMaterial);
            block.SetColor("_EmissionColor", new Color(.12f, .6f, .8f) * (.2f + strength));
            screen.SetPropertyBlock(block, screenMaterial);
            for (int i = 0; i < paddleRenderers.Length; i++)
            {
                paddleRenderers[i].GetPropertyBlock(block);
                block.SetColor("_EmissionColor", new Color(.06f, .3f, .5f) * (Discharging ? strength : 0));
                paddleRenderers[i].SetPropertyBlock(block);
            }
        }
    }
}
