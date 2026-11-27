using UnityEngine;

namespace Lacetania.Roulette
{
    // One reusable world-space emitter per weapon. Smoke survives hiding the gun.
    public sealed class MuzzleParticles : MonoBehaviour
    {
        public Material fireMaterial, smokeMaterial;
        public Light burstLight;
        private GameObject pool;
        private Material flameMaterial;
        private ParticleSystem flame, sparks, smoke;
        private float firedAt;
        private float peak;
        private Vector3 origin;
        private bool smokePending;
        private const float FlashSeconds = .14f;
        public ParticleSystem Smoke => smoke;
        public ParticleSystem Flame => flame;

        public void Fire(bool live, bool closeToBody = false)
        {
            gameObject.SetActive(true);
            if (pool == null)
            {
                pool = new GameObject(name + "_Particulas");
                flameMaterial = new Material(Resources.Load<Shader>("Fogonazo"));
                flame = Create("Fuego", flameMaterial, .15f, .094f, .68f, 20);
                flame.transform.localPosition = Vector3.forward * .032f;
                sparks = Create("Ascuas", fireMaterial, .29f, .004f, 1.45f, 28);
                smoke = Create("Humo", smokeMaterial, 2.1f, .026f, .10f, 40);
                var main = sparks.main;
                main.gravityModifier = .2f;
                var smokeMain = smoke.main;
                smokeMain.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
                var velocity = smoke.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.x = new ParticleSystem.MinMaxCurve(-.012f, .012f);
                velocity.y = new ParticleSystem.MinMaxCurve(.055f, .085f);
                velocity.z = new ParticleSystem.MinMaxCurve(-.012f, .012f);
                var noise = smoke.noise;
                noise.enabled = true;
                noise.strength = .018f;
                noise.frequency = 2f;
                noise.scrollSpeed = .25f;
                var size = smoke.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, .6f, 1, 4.8f));
                Fade(flame, new Color(1f, .72f, .26f, .9f));
                var fireGradient = new Gradient();
                fireGradient.SetKeys(new[] {
                    new GradientColorKey(new Color(1f, .9f, .65f), 0),
                    new GradientColorKey(new Color(1f, .34f, .035f), .4f),
                    new GradientColorKey(new Color(.3f, .05f, .01f), 1) },
                    new[] { new GradientAlphaKey(.95f, 0), new GradientAlphaKey(.75f, .25f), new GradientAlphaKey(0, 1) });
                var fireColor = flame.colorOverLifetime;
                fireColor.color = fireGradient;
                Fade(sparks, new Color(1f, .46f, .12f, 1f));
                Fade(smoke, new Color(.43f, .45f, .47f, .20f));
            }
            origin = transform.position;
            pool.transform.SetPositionAndRotation(origin, transform.rotation);
            if (!live)
            {
                EmitSmoke(12);
                gameObject.SetActive(false);
                return;
            }

            flame.Play();
            sparks.Play();
            flame.Emit(13);
            sparks.Emit(17);
            firedAt = Time.time;
            smokePending = true;
            peak = 1.25f;
            if (closeToBody) peak *= .68f;
            if (burstLight != null)
            {
                burstLight.range = 1.05f;
                burstLight.intensity = peak;
                burstLight.enabled = true;
            }
        }

        private ParticleSystem Create(string label, Material material, float lifetime, float size, float speed, int limit)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(pool.transform, false);
            var system = obj.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = .1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * .65f, lifetime);
            main.startSize = new ParticleSystem.MinMaxCurve(size * .7f, size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .5f, speed);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = limit;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = .004f;
            shape.angle = label == "Ascuas" ? 18f : 7f;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            if (label == "Ascuas")
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 2f;
                renderer.velocityScale = .04f;
            }
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        private static void Fade(ParticleSystem system, Color tint)
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(tint, 0), new GradientColorKey(tint, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(tint.a, .08f), new GradientAlphaKey(0, 1) });
            var color = system.colorOverLifetime;
            color.enabled = true;
            color.color = gradient;
        }

        private void LateUpdate()
        {
            float age = Time.time - firedAt;
            // A dense plume at the muzzle would hide the first frames of the flame.
            if (smokePending && age >= .075f)
            {
                smokePending = false;
                EmitSmoke(18);
            }
            float remaining = 1f - age / FlashSeconds;
            if (remaining <= 0)
            {
                gameObject.SetActive(false);
                return;
            }
            if (burstLight != null)
            {
                burstLight.transform.position = origin;
                burstLight.intensity = peak * remaining * remaining;
            }
        }

        private void EmitSmoke(int count)
        {
            smoke.Play();
            smoke.Emit(count);
        }

        public void Clear()
        {
            if (pool != null)
                foreach (var system in new[] { flame, sparks, smoke })
                    system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            smokePending = false;
            if (burstLight != null) burstLight.enabled = false;
        }
        private void OnDestroy()
        {
            if (pool != null) Destroy(pool);
            if (flameMaterial != null) Destroy(flameMaterial);
        }
    }
}
