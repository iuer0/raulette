using System.Collections;
using UnityEngine;

namespace Lacetania.Roulette
{
    public sealed class GameAudio : MonoBehaviour
    {
        public AudioClip gameMusic, endingMusic, shotLive, shotBlank, click, item, reload, hurt;
        private AudioSource music;
        private AudioSource effects;
        private AudioSource gunshot;
        private AudioSource impact;
        private AudioClip electricZap;
        private Coroutine shotFade;
        private Coroutine damageCue;
        private Coroutine musicRecovery;
        private Coroutine endingTransition;
        private float musicVolume, effectsVolume;

        private void Awake()
        {
            music = gameObject.AddComponent<AudioSource>();
            effects = gameObject.AddComponent<AudioSource>();
            gunshot = gameObject.AddComponent<AudioSource>();
            impact = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            effects.playOnAwake = gunshot.playOnAwake = impact.playOnAwake = false;
            musicVolume = .30f * GamePreferences.Music;
            effectsVolume = GamePreferences.Effects;
            effects.volume = impact.volume = effectsVolume;
            PlayGameMusic();
            electricZap = CreateElectricZap();
        }

        public void PlayGameMusic()
        {
            StopMusicTransitions();
            music.Stop();
            music.clip = gameMusic;
            music.loop = true;
            music.volume = musicVolume;
            if (gameMusic != null) music.Play();
        }

        public void PlayEndingMusic()
        {
            StopMusicTransitions();
            endingTransition = StartCoroutine(TransitionToEnding());
        }

        private void StopMusicTransitions()
        {
            if (musicRecovery != null) StopCoroutine(musicRecovery);
            if (endingTransition != null) StopCoroutine(endingTransition);
            musicRecovery = endingTransition = null;
        }

        private IEnumerator TransitionToEnding()
        {
            float startVolume = music.volume;
            const float fadeOut = .45f;
            const float fadeIn = .8f;
            for (float elapsed = 0; elapsed < fadeOut; elapsed += Time.unscaledDeltaTime)
            {
                music.volume = Mathf.Lerp(startVolume, 0, elapsed / fadeOut);
                yield return null;
            }
            music.Stop();
            music.clip = endingMusic;
            music.loop = false;
            music.volume = 0;
            if (endingMusic != null) music.Play();
            for (float elapsed = 0; elapsed < fadeIn; elapsed += Time.unscaledDeltaTime)
            {
                music.volume = Mathf.Lerp(0, musicVolume, elapsed / fadeIn);
                yield return null;
            }
            music.volume = musicVolume;
            endingTransition = null;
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
                gunshot.volume = (live ? 1f : .80f) * effectsVolume;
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
            float ducked = musicVolume * (.08f / .30f);
            music.volume = ducked;
            yield return new WaitForSeconds(.55f);
            for (float elapsed = 0; elapsed < .55f; elapsed += Time.deltaTime)
            {
                music.volume = Mathf.Lerp(ducked, musicVolume, elapsed / .55f);
                yield return null;
            }
            music.volume = musicVolume;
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
            yield return new WaitForSeconds(.22f);
            AudioClip cue = atSelf ? hurt : null;
            if (cue != null)
            {
                impact.clip = cue;
                impact.volume = .50f * effectsVolume;
                impact.Play();
            }
            damageCue = null;
        }

        public void Discharge()
        {
            if (electricZap != null) impact.PlayOneShot(electricZap, .32f);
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
