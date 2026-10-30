using UnityEngine;

namespace Starfall
{
    /// <summary>Owns Time.timeScale: pause, short hit-stops, slow-motion moments and the accessibility game speed.</summary>
    public class TimeController : MonoBehaviour
    {
        public static readonly float[] SpeedOptions = { 1f, 0.9f, 0.8f, 0.7f };

        float hitStop;
        float slowTimer;
        float slowScale = 1f;
        float scale = 1f;
        bool inHitStop;

        public bool Paused { get; set; }

        static float GameSpeed => SpeedOptions[Mathf.Clamp(SaveSystem.Settings.gameSpeed, 0, SpeedOptions.Length - 1)] * TestScale;

        /// <summary>Automated test hook (-autotest-timescale): long balance runs in fast-forward.</summary>
        public static float TestScale = 1f;

        /// <summary>Freezes gameplay for a few milliseconds (real time). Longer requests win.</summary>
        public void HitStop(float seconds)
        {
            hitStop = Mathf.Max(hitStop, Mathf.Min(seconds, 0.2f));
        }

        public void SlowMotion(float s, float seconds)
        {
            slowScale = Mathf.Min(slowScale, s);
            slowTimer = Mathf.Max(slowTimer, seconds);
        }

        public void ResetAll()
        {
            hitStop = 0f;
            slowTimer = 0f;
            slowScale = 1f;
            scale = 1f;
            inHitStop = false;
            Paused = false;
            Time.timeScale = GameSpeed;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Paused)
            {
                Time.timeScale = 0f;
                return;
            }
            if (hitStop > 0f) hitStop -= dt;
            if (slowTimer > 0f)
            {
                slowTimer -= dt;
                if (slowTimer <= 0f) slowScale = 1f;
            }
            if (hitStop > 0f)
            {
                scale = 0.03f;
                inHitStop = true;
            }
            else if (inHitStop)
            {
                // hit-stops end with a hard cut, that is what makes them feel punchy
                inHitStop = false;
                scale = slowScale;
            }
            else
            {
                // ease back from slow-motion instead of snapping
                scale = slowScale < scale ? slowScale : Mathf.MoveTowards(scale, slowScale, dt * 2.5f);
            }
            Time.timeScale = scale * GameSpeed;
        }
    }
}
