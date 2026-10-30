using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Starfall
{
    /// <summary>Drives URP post-processing for feedback: bloom pulses, chromatic aberration, damage vignette.</summary>
    public class PostFX : MonoBehaviour
    {
        Bloom bloom;
        ChromaticAberration chroma;
        Vignette vignette;
        ColorAdjustments color;
        LensDistortion lens;
        FilmGrain grain;

        float baseBloom = 1.2f, baseChroma = 0.06f, baseVignette = 0.3f;
        float bloomPulse, chromaPulse, damage, lensPulse;
        float saturationTarget, saturation;

        public void Init(Volume volume)
        {
            if (volume == null || volume.sharedProfile == null) return;
            var profile = volume.profile; // runtime instance, keeps the asset untouched
            profile.TryGet(out bloom);
            profile.TryGet(out chroma);
            profile.TryGet(out vignette);
            profile.TryGet(out color);
            profile.TryGet(out lens);
            profile.TryGet(out grain);
            if (bloom != null) baseBloom = bloom.intensity.value;
            if (chroma != null) baseChroma = chroma.intensity.value;
            if (vignette != null) baseVignette = vignette.intensity.value;
        }

        bool FlashesAllowed => SaveSystem.Settings.flashes;

        public void Bloom(float amount) { if (FlashesAllowed) bloomPulse = Mathf.Max(bloomPulse, amount); }
        public void Chroma(float amount) { chromaPulse = Mathf.Max(chromaPulse, amount); }
        public void Damage() { damage = 1f; chromaPulse = Mathf.Max(chromaPulse, 0.7f); }
        public void Lens(float amount) { lensPulse = Mathf.Max(lensPulse, amount); }
        public void SetDesaturated(bool on) { saturationTarget = on ? -75f : 0f; }

        /// <summary>Pause look: the frozen game recedes (desaturated, darker vignette) behind the menu.</summary>
        public void SetPaused(bool on) { pausedTarget = on ? 1f : 0f; }
        float pausedTarget, paused;

        /// <summary>0 low, 1 medium, 2 high.</summary>
        public void SetQuality(int q)
        {
            if (bloom != null) bloom.highQualityFiltering.value = q >= 2;
            if (grain != null) grain.active = q >= 1;
            if (chroma != null) chroma.active = q >= 1;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bloomPulse = Mathf.MoveTowards(bloomPulse, 0f, dt * 2.5f);
            chromaPulse = Mathf.MoveTowards(chromaPulse, 0f, dt * 2.2f);
            damage = Mathf.MoveTowards(damage, 0f, dt * 2.0f);
            lensPulse = Mathf.MoveTowards(lensPulse, 0f, dt * 1.6f);
            saturation = Mathf.MoveTowards(saturation, saturationTarget, dt * 90f);

            if (bloom != null) bloom.intensity.value = baseBloom + bloomPulse * 0.9f;
            // chromatic aberration only as a short damage cue, never as a permanent look
            if (chroma != null) chroma.intensity.value = Mathf.Clamp01(baseChroma + chromaPulse * 0.45f);
            if (vignette != null)
            {
                vignette.intensity.value = baseVignette + damage * 0.22f;
                vignette.color.value = Color.Lerp(Color.black, new Color(0.75f, 0f, 0.12f), damage);
            }
            if (lens != null)
            {
                // scale up while distorting so the screen corners never reveal black edges
                lens.intensity.value = -lensPulse * 0.3f;
                lens.scale.value = 1f + lensPulse * 0.32f;
            }
            paused = Mathf.MoveTowards(paused, pausedTarget, dt * 5f);
            if (color != null)
            {
                color.saturation.value = saturation - 6f - paused * 55f;
                color.postExposure.value = -paused * 0.6f;
            }
        }
    }
}
