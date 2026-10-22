using System.Collections;
using UnityEngine;

namespace Lacetania.Roulette
{
    public sealed class GameAudio : MonoBehaviour
    {
        public AudioClip gameMusic, alternateGameMusic, shotLive, shotBlank, click, item, reload, hurt;
        private AudioSource music;
        private AudioSource effects;
        private AudioSource gunshot;
        private AudioSource impact;
        private AudioClip electricZap;
        private Coroutine shotFade;
        private Coroutine damageCue;
        private Coroutine musicRecovery;

        private void Awake()
        {
            music = gameObject.AddComponent<AudioSource>();
            effects = gameObject.AddComponent<AudioSource>();
            gunshot = gameObject.AddComponent<AudioSource>();
            impact = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.volume = .30f;
            music.playOnAwake = false;
            effects.playOnAwake = gunshot.playOnAwake = impact.playOnAwake = false;
            music.clip = alternateGameMusic != null && Random.Range(0, 2) == 1
                ? alternateGameMusic : gameMusic;
            if (music.clip != null) music.Play();
            electricZap = CreateElectricZap();
        }

        public void Play(AudioClip clip)
        {
            if (clip != null) effects.PlayOneShot(clip);
        }
        public void Shoot(bool live, bool atSelf)
        {
            if (shotFade != null) StopCoroutine(shotFade);
            gunshot.Stop();
            gunshot.clip = live ? shotLive : shotBlank;
            if (gunshot.clip != null)
            {
                gunshot.volume = live ? 1f : .80f;
                gunshot.Play();
                shotFade = StartCoroutine(FadeShot(live ? .53f : .32f));
            }
            if (!live) return;
            if (musicRecovery != null) StopCoroutine(musicRecovery);
            musicRecovery = StartCoroutine(DuckMusic());
            if (damageCue != null) StopCoroutine(damageCue);
            damageCue = StartCoroutine(DelayedDamageCue(atSelf));
        }

        private IEnumerator DuckMusic()
        {
            music.volume = .08f;
            yield return new WaitForSeconds(.55f);
            for (float elapsed = 0; elapsed < .55f; elapsed += Time.deltaTime)
            {
                music.volume = Mathf.Lerp(.08f, .30f, elapsed / .55f);
                yield return null;
            }
            music.volume = .30f;
            musicRecovery = null;
        }

        private IEnumerator FadeShot(float seconds)
        {
            float initialVolume = gunshot.volume;
            float fadeFrom = Mathf.Max(0, seconds - .11f);
            for (float elapsed = 0; elapsed < seconds; elapsed += Time.deltaTime)
            {
                if (elapsed > fadeFrom)
                    gunshot.volume = initialVolume * (1f - Mathf.Clamp01((elapsed - fadeFrom) / .11f));
                yield return null;
            }
            gunshot.Stop();
            shotFade = null;
        }

        private IEnumerator DelayedDamageCue(bool atSelf)
        {
            yield return new WaitForSeconds(atSelf ? .22f : .57f);
            AudioClip cue = atSelf ? hurt : electricZap;
            if (cue != null)
            {
                impact.clip = cue;
                impact.volume = atSelf ? .50f : .42f;
                impact.Play();
            }
            damageCue = null;
        }

        private static AudioClip CreateElectricZap()
        {
            const int rate = 22050;
            const int count = 6615; // 0,3 segundos.
            var samples = new float[count];
            var noise = new System.Random(4147);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float envelope = Mathf.Sin(Mathf.PI * i / (count - 1f));
                envelope *= envelope;
                float buzz = Mathf.Sin(2f * Mathf.PI * (65f * t + 240f * t * t));
                float crackle = (float)(noise.NextDouble() * 2.0 - 1.0);
                samples[i] = (buzz * .50f + crackle * .40f) * envelope;
            }
            var clip = AudioClip.Create("Descarga_electrica_provisional", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (electricZap != null) Destroy(electricZap);
        }
    }
}
