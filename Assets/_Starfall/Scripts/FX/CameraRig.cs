using UnityEngine;

namespace Starfall
{
    /// <summary>Trauma based screen shake, directional kicks, zoom punches and a subtle player-follow drift.</summary>
    public class CameraRig : MonoBehaviour
    {
        float trauma;
        Vector2 kick;
        float zoomPunch;
        float seed;
        Camera cam;
        float drift;

        void Awake()
        {
            cam = GetComponent<Camera>();
            seed = Random.value * 100f;
        }

        float ShakeSetting => SaveSystem.Settings.shake == 0 ? 0f : SaveSystem.Settings.shake == 1 ? 0.45f : 1f;

        public void AddTrauma(float amount)
        {
            trauma = Mathf.Clamp01(trauma + amount);
        }

        public void Kick(Vector2 dir)
        {
            kick += dir;
        }

        public void Punch(float amount)
        {
            zoomPunch = Mathf.Max(zoomPunch, amount);
        }

        public void ResetAll()
        {
            trauma = 0f;
            kick = Vector2.zero;
            zoomPunch = 0f;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            float paused = GameManager.I != null && GameManager.I.State == GameState.Paused ? 0f : 1f;
            trauma = Mathf.Max(0f, trauma - dt * 1.4f);
            kick = Vector2.Lerp(kick, Vector2.zero, 1f - Mathf.Exp(-dt * 14f));
            zoomPunch = Mathf.Lerp(zoomPunch, 0f, 1f - Mathf.Exp(-dt * 8f));

            float shake = trauma * trauma * ShakeSetting * paused;
            float t = Time.unscaledTime * 22f;
            Vector2 off = new Vector2(Mathf.PerlinNoise(seed, t) - 0.5f, Mathf.PerlinNoise(seed + 7f, t) - 0.5f) * 1.1f * shake;
            float rot = (Mathf.PerlinNoise(seed + 13f, t) - 0.5f) * 3.5f * shake;

            var gm = GameManager.I;
            float targetDrift = 0f;
            if (gm != null && gm.Player != null && gm.Player.isActiveAndEnabled) targetDrift = gm.Player.transform.position.x * 0.035f;
            drift = Mathf.Lerp(drift, targetDrift, 1f - Mathf.Exp(-dt * 2f));

            Vector2 k = kick * ShakeSetting;
            transform.localPosition = new Vector3(off.x + k.x + drift, off.y + k.y, -10f);
            transform.localRotation = Quaternion.Euler(0f, 0f, rot);
            if (cam != null) cam.orthographicSize = Arena.Top * (1f - zoomPunch * 0.04f * ShakeSetting);
        }
    }
}
