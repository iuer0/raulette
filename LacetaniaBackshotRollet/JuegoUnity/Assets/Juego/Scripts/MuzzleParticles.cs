using UnityEngine;

namespace Lacetania.Roulette
{
    // One reusable world-space emitter per weapon. Smoke survives hiding the gun.
    public sealed class MuzzleParticles : MonoBehaviour
    {
        public Material fireMaterial, smokeMaterial;
        public Light burstLight;
        private GameObject pool;
        private ParticleSystem flame, sparks, smoke;
        private float firedAt;
        public ParticleSystem Smoke => smoke;
        public ParticleSystem Flame => flame;

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (pool == null)
            {
                pool = new GameObject(name + "_Particulas");
                flame = Create("Fuego", fireMaterial, .075f, .025f, .9f, 12);
                sparks = Create("Ascuas", fireMaterial, .24f, .003f, .8f, 16);
                smoke = Create("Humo", smokeMaterial, 1.65f, .027f, .035f, 24);
                var main = sparks.main;
                main.gravityModifier = .2f;
                var smokeMain = smoke.main;
                smokeMain.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
                var velocity = smoke.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.x = new ParticleSystem.MinMaxCurve(-.012f, .012f);
                velocity.y = new ParticleSystem.MinMaxCurve(.045f, .075f);
                velocity.z = new ParticleSystem.MinMaxCurve(-.012f, .012f);
                var noise = smoke.noise;
                noise.enabled = true;
                noise.strength = .018f;
                noise.frequency = 2f;
                noise.scrollSpeed = .25f;
                var size = smoke.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, .5f, 1, 4f));
                Fade(flame, new Color(1f, .72f, .26f, .9f));
                var fireGradient = new Gradient();
                fireGradient.SetKeys(new[] {
                    new GradientColorKey(new Color(1f, .9f, .65f), 0),
                    new GradientColorKey(new Color(1f, .34f, .035f), .4f),
                    new GradientColorKey(new Color(.3f, .05f, .01f), 1) },
                    new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.9f, .08f), new GradientAlphaKey(0, 1) });
                var fireColor = flame.colorOverLifetime;
                fireColor.color = fireGradient;
                Fade(sparks, new Color(1f, .46f, .12f, 1f));
                Fade(smoke, new Color(.40f, .43f, .46f, .24f));
            }
            pool.transform.SetPositionAndRotation(transform.position, transform.rotation);
            flame.Play();
            sparks.Play();
            smoke.Play();
            flame.Emit(5);
            sparks.Emit(7);
            smoke.Emit(9);
            firedAt = Time.time;
            if (burstLight != null) { burstLight.intensity = .65f; burstLight.enabled = true; }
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
            if (label != "Humo")
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = label == "Fuego" ? 1.5f : 2f;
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

        private void Update()
        {
            if (burstLight != null)
                burstLight.intensity = .65f * Mathf.Pow(Mathf.Clamp01(1f - (Time.time - firedAt) / .07f), 2);
        }

        private void OnDisable() { if (burstLight != null) burstLight.enabled = false; }
        private void OnDestroy() { if (pool != null) Destroy(pool); }
    }
}
