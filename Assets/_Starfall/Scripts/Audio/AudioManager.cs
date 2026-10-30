using System.Collections;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Pooled SFX voices with per-sound rate limiting, a dedicated laser loop and cross-faded music.
    /// Volumes come from <see cref="SaveSystem.Settings"/>.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        const int VoiceCount = 28;

        SfxEntry[] entries;
        float[] lastPlayed;
        AudioSource[] voices;
        int nextVoice;
        AudioSource laserSource;
        AudioSource[] music = new AudioSource[2];
        AudioLowPassFilter[] musicFilters = new AudioLowPassFilter[2];
        int activeMusic;
        Coroutine musicFade;
        float musicTargetVolume = 1f;
        float laserTarget;

        public float SfxVolume => SaveSystem.Settings.sfx / 10f;
        public float MusicVolume => SaveSystem.Settings.music / 10f * 0.75f;

        public void Init(GameDatabase db)
        {
            int n = System.Enum.GetValues(typeof(SfxId)).Length;
            entries = new SfxEntry[n];
            lastPlayed = new float[n];
            foreach (var e in db.sfx)
                if (e != null && e.clip != null) entries[(int)e.id] = e;

            voices = new AudioSource[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                voices[i] = src;
            }

            laserSource = gameObject.AddComponent<AudioSource>();
            laserSource.loop = true;
            laserSource.playOnAwake = false;
            var laser = entries[(int)SfxId.LaserLoop];
            if (laser != null) laserSource.clip = laser.clip;
            laserSource.volume = 0f;

            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Music" + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.loop = true;
                src.playOnAwake = false;
                src.ignoreListenerPause = true;
                src.volume = 0f;
                music[i] = src;
                musicFilters[i] = go.AddComponent<AudioLowPassFilter>();
                musicFilters[i].cutoffFrequency = 22000f;
            }
            ApplySettings();
        }

        public void ApplySettings()
        {
            AudioListener.volume = SaveSystem.Settings.master / 10f;
            if (music[activeMusic] != null && musicFade == null) music[activeMusic].volume = MusicVolume * musicTargetVolume;
        }

        /// <summary>Plays a one-shot. UI sounds ignore listener pause so menus are audible while paused.</summary>
        public void Play(SfxId id, float volume = 1f, float pitch = 1f)
        {
            var e = entries[(int)id];
            if (e == null) return;
            float now = Time.unscaledTime;
            if (now - lastPlayed[(int)id] < e.minInterval) return;
            lastPlayed[(int)id] = now;

            var src = voices[nextVoice];
            nextVoice = (nextVoice + 1) % VoiceCount;
            src.Stop();
            src.clip = e.clip;
            src.volume = e.volume * volume * SfxVolume;
            src.pitch = pitch * (1f + Random.Range(-e.pitchJitter, e.pitchJitter)) * (Time.timeScale < 0.9f && Time.timeScale > 0.05f ? Mathf.Lerp(0.75f, 1f, Time.timeScale) : 1f);
            src.ignoreListenerPause = id == SfxId.UiMove || id == SfxId.UiSelect || id == SfxId.UiBack || id == SfxId.Highscore || id == SfxId.GameOver;
            src.Play();
        }

        public void SetLaser(bool on)
        {
            laserTarget = on ? 1f : 0f;
            if (on && !laserSource.isPlaying && laserSource.clip != null) laserSource.Play();
        }

        void Update()
        {
            var e = entries[(int)SfxId.LaserLoop];
            float maxVol = (e != null ? e.volume : 0.6f) * SfxVolume;
            laserSource.volume = Mathf.MoveTowards(laserSource.volume, laserTarget * maxVol, Time.unscaledDeltaTime * 6f);
            laserSource.pitch = 0.95f + Mathf.PerlinNoise(Time.time * 3f, 0f) * 0.1f;
            if (laserTarget <= 0f && laserSource.volume <= 0.001f && laserSource.isPlaying) laserSource.Stop();
        }

        public void SetPaused(bool paused)
        {
            AudioListener.pause = paused;
            foreach (var f in musicFilters) f.cutoffFrequency = paused ? 900f : 22000f;
        }

        public void PlayMusic(AudioClip clip, float fadeTime)
        {
            if (clip == null) return;
            if (music[activeMusic].clip == clip && music[activeMusic].isPlaying && musicTargetVolume > 0.99f) return;
            if (musicFade != null) StopCoroutine(musicFade);
            musicFade = StartCoroutine(CrossFade(clip, fadeTime));
        }

        public void StopMusic(float fadeTime)
        {
            if (musicFade != null) StopCoroutine(musicFade);
            musicFade = StartCoroutine(CrossFade(null, fadeTime));
        }

        IEnumerator CrossFade(AudioClip clip, float time)
        {
            var from = music[activeMusic];
            AudioSource to = null;
            if (clip != null)
            {
                activeMusic = 1 - activeMusic;
                to = music[activeMusic];
                to.clip = clip;
                to.volume = 0f;
                to.Play();
            }
            else
            {
                music[1 - activeMusic].Stop();
            }
            float fromStart = from.volume;
            float t = 0f;
            while (t < time)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / time);
                from.volume = fromStart * (1f - k);
                if (to != null) to.volume = MusicVolume * k;
                yield return null;
            }
            from.volume = 0f;
            if (from != to) from.Stop();
            if (to != null) to.volume = MusicVolume;
            musicTargetVolume = clip != null ? 1f : 0f;
            musicFade = null;
        }
    }
}
