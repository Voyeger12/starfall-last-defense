using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// Flight paths for the cinematic: a Catmull-Rom spline through 3D waypoints (x, y in focal-plane pixels,
    /// z = depth: 1 = focal plane, larger = farther), sampled by arc length so speed is controlled separately.
    /// </summary>
    public class FlightPath
    {
        readonly List<Vector3> samples = new List<Vector3>();
        readonly List<float> dist = new List<float>();
        public float Length { get; private set; }

        public FlightPath(params Vector3[] pts)
        {
            if (pts.Length == 1) pts = new[] { pts[0], pts[0] };
            var p = new List<Vector3> { pts[0] * 2f - pts[1] };
            p.AddRange(pts);
            p.Add(pts[pts.Length - 1] * 2f - pts[pts.Length - 2]);
            for (int seg = 1; seg < p.Count - 2; seg++)
                for (int k = 0; k < 48; k++)
                    samples.Add(CatmullRom(p[seg - 1], p[seg], p[seg + 1], p[seg + 2], k / 48f));
            samples.Add(pts[pts.Length - 1]);
            dist.Add(0f);
            for (int i = 1; i < samples.Count; i++) dist.Add(dist[i - 1] + Vector2.Distance(samples[i], samples[i - 1]) + Mathf.Abs(samples[i].z - samples[i - 1].z) * 300f);
            Length = dist[dist.Count - 1];
        }

        static Vector3 CatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
        }

        /// <summary>Point at a fraction (0..1) of the path's arc length.</summary>
        public Vector3 At(float s)
        {
            float target = Mathf.Clamp01(s) * Length;
            int lo = 0, hi = dist.Count - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (dist[mid] < target) lo = mid; else hi = mid;
            }
            float span = dist[hi] - dist[lo];
            return Vector3.Lerp(samples[lo], samples[hi], span > 1e-4f ? (target - dist[lo]) / span : 0f);
        }
    }

    /// <summary>
    /// Speed profile of a manoeuvre: start speed → acceleration → cruise → braking → end speed (all as fractions of
    /// cruise speed). Integrated once into a distance table, so <see cref="Distance"/> is exact and smooth.
    /// </summary>
    public class SpeedProfile
    {
        readonly float[] table = new float[129];

        public SpeedProfile(float accel, float brake, float startSpeed = 0f, float endSpeed = 0f)
        {
            float acc = 0f;
            table[0] = 0f;
            for (int i = 1; i < table.Length; i++)
            {
                float u = (i - 0.5f) / (table.Length - 1);
                acc += Velocity(u, accel, brake, startSpeed, endSpeed);
                table[i] = acc;
            }
            for (int i = 1; i < table.Length; i++) table[i] /= acc;
        }

        static float Velocity(float u, float a, float b, float v0, float v1)
        {
            float up = a > 0f ? Mathf.SmoothStep(0f, 1f, u / a) : 1f;
            float down = b > 0f ? Mathf.SmoothStep(0f, 1f, (1f - u) / b) : 1f;
            float v = Mathf.Lerp(v0, 1f, up);
            return Mathf.Lerp(v1, v, down) + 1e-4f;
        }

        public float Distance(float u)
        {
            u = Mathf.Clamp01(u) * (table.Length - 1);
            int i = Mathf.Min((int)u, table.Length - 2);
            return Mathf.Lerp(table[i], table[i + 1], u - i);
        }

        public static readonly SpeedProfile Heavy = new SpeedProfile(0.45f, 0.4f);
        public static readonly SpeedProfile Agile = new SpeedProfile(0.18f, 0.22f);
        public static readonly SpeedProfile Dive = new SpeedProfile(0.35f, 0f, 0.1f, 1f);
        public static readonly SpeedProfile Launch = new SpeedProfile(0.55f, 0f, 0f, 1f);
        public static readonly SpeedProfile Arrive = new SpeedProfile(0f, 0.5f, 1f, 0f);
    }

    /// <summary>How a hull class handles: turn authority, response, engine look and navigation lights.</summary>
    public class HullClass
    {
        public float turnRate;        // max yaw rate (deg/s)
        public float turnStiffness;   // spring towards the wanted heading
        public float accelRef;        // acceleration (px/s²) that reads as full thrust
        public float idleThrust;      // engines never fully dark while under way
        public float plume;           // plume length at full thrust (× hull size)
        public float glow;            // engine glow size (× hull size)
        public Vector2 engine;        // engine position (× size, local, ship points up)
        public Color engineColor;
        public float blur;            // screen speed (px/s) where motion ghosts start
        public NavLight[] lights;

        public struct NavLight { public Vector2 pos; public Color color; public float period, phase, duty, size; }

        static NavLight L(float x, float y, Color c, float period, float phase, float duty, float size = 0.08f)
            => new NavLight { pos = new Vector2(x, y), color = c, period = period, phase = phase, duty = duty, size = size };

        static readonly Color Red = new Color(1f, 0.25f, 0.25f), Green = new Color(0.35f, 1f, 0.55f), White = new Color(1f, 1f, 1f), Kryth = new Color(1f, 0.3f, 0.35f);

        /// <summary>Kryth raider: fast, sharp turns, aggressive burns, pulsing red seams.</summary>
        public static readonly HullClass Raider = new HullClass
        {
            turnRate = 260f, turnStiffness = 60f, accelRef = 1400f, idleThrust = 0.15f, plume = 0.9f, glow = 0.6f,
            engine = new Vector2(0f, -0.42f), engineColor = new Color(1f, 0.35f, 0.4f), blur = 900f,
            lights = new[] { L(0f, 0.06f, Kryth, 1.1f, 0f, 0.55f, 0.16f) },
        };

        /// <summary>Refugee ark: a laden freighter – slow to turn, long burns, steady.</summary>
        public static readonly HullClass Ark = new HullClass
        {
            turnRate = 20f, turnStiffness = 4f, accelRef = 260f, idleThrust = 0.25f, plume = 0.9f, glow = 0.5f,
            engine = new Vector2(0f, -0.46f), engineColor = new Color(0.55f, 0.85f, 1f), blur = 9999f,
            lights = new[] { L(-0.22f, 0.25f, Red, 1.6f, 0f, 0.5f), L(0.22f, 0.25f, Green, 1.6f, 0f, 0.5f), L(0f, 0.47f, White, 1.3f, 0.3f, 0.08f, 0.1f) },
        };

        /// <summary>Starfall interceptor: precise, quick but controlled, clean thrust.</summary>
        public static readonly HullClass Interceptor = new HullClass
        {
            turnRate = 140f, turnStiffness = 30f, accelRef = 900f, idleThrust = 0.2f, plume = 1.1f, glow = 0.55f,
            engine = new Vector2(0f, -0.44f), engineColor = new Color(0.45f, 0.9f, 1f), blur = 1100f,
            lights = new[] { L(-0.44f, -0.12f, Red, 1.4f, 0f, 0.5f, 0.05f), L(0.44f, -0.12f, Green, 1.4f, 0f, 0.5f, 0.05f), L(0f, 0.3f, White, 1.2f, 0.6f, 0.07f, 0.06f) },
        };
    }

    /// <summary>
    /// One cinematic ship. Position comes from the choreography (paths); the hull's orientation follows a damped
    /// spring with the class' turn authority, so heading and travel direction may differ (inertia, anticipation).
    /// Thrust is derived from the actual acceleration along the hull axis: main engine plume on acceleration,
    /// a nose flare when braking, side puffs when the hull is turning. Size comes from depth (perspective).
    /// </summary>
    public class ShipActor
    {
        public readonly RectTransform root;
        public readonly HullClass cls;
        public float depth = 1f;
        readonly Image hull, plume, engineGlow, retro, rcsL, rcsR;
        readonly Image[] ghosts = new Image[2];
        readonly Image[] lights;
        float heading, angVel;
        Vector2 lastScreen, vel, accel;
        bool placed;
        float phase;

        public Vector2 ScreenPos => root.anchoredPosition;
        public float Heading => heading;
        public Vector2 Forward => new Vector2(-Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
        public bool Visible => root.gameObject.activeSelf;
        /// <summary>Set by <see cref="Drive"/>; ships nobody drove this frame are hidden by the cinematic.</summary>
        public bool touched;

        public ShipActor(Transform parent, Sprite sprite, HullClass c, float seed)
        {
            cls = c;
            phase = seed;
            root = UIFactory.Place(UIFactory.Rect("Ship", parent), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100));
            for (int i = 0; i < ghosts.Length; i++) ghosts[i] = Part(sprite, Color.clear, true);
            plume = Part(MenuKit.S("story_trail"), Color.clear, false);
            plume.rectTransform.pivot = new Vector2(0.5f, 1f);
            engineGlow = Part(MenuKit.S("glow_soft"), Color.clear, false);
            hull = Part(sprite, Color.white, true);
            retro = Part(MenuKit.S("glow_soft"), Color.clear, false);
            rcsL = Part(MenuKit.S("glow_soft"), Color.clear, false);
            rcsR = Part(MenuKit.S("glow_soft"), Color.clear, false);
            lights = new Image[c.lights.Length];
            for (int i = 0; i < lights.Length; i++) lights[i] = Part(MenuKit.S("glow_soft"), Color.clear, false);
            root.gameObject.SetActive(false);
        }

        Image Part(Sprite s, Color c, bool aspect)
        {
            var img = UIFactory.Img(root, s, c);
            img.raycastTarget = false;
            img.preserveAspect = aspect;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            return img;
        }

        public void Hide()
        {
            if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
            placed = false;
        }

        /// <summary>
        /// Places the ship. <paramref name="wantHeading"/> is the orientation the pilot steers for (degrees, 0 = up);
        /// <paramref name="baseSize"/> is the hull size at depth 1; <paramref name="light"/> = screen direction of the key light.
        /// </summary>
        public void Drive(Vector2 screen, float wantHeading, float baseSize, float alpha, float dt, Vector2 light, float zoomAt, Color tint)
        {
            if (alpha <= 0.002f) { Hide(); return; }
            touched = true;
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            if (!placed)
            {
                placed = true;
                heading = wantHeading;
                angVel = 0f;
                lastScreen = screen;
                vel = accel = Vector2.zero;
            }
            dt = Mathf.Max(dt, 1e-4f);
            Vector2 v = (screen - lastScreen) / dt;
            Vector2 a = (v - vel) / dt;
            vel = Vector2.Lerp(vel, v, Mathf.Clamp01(dt * 12f));
            accel = Vector2.Lerp(accel, a, Mathf.Clamp01(dt * 6f));
            lastScreen = screen;

            // heading: damped spring with a hard turn-rate limit (big hulls simply cannot snap around)
            float err = Mathf.DeltaAngle(heading, wantHeading);
            float k = cls.turnStiffness;
            angVel += (k * err - 2f * Mathf.Sqrt(k) * angVel) * dt;
            angVel = Mathf.Clamp(angVel, -cls.turnRate, cls.turnRate);
            heading += angVel * dt;

            float size = baseSize / depth * zoomAt;
            root.anchoredPosition = screen;
            root.sizeDelta = new Vector2(size, size);
            root.localRotation = Quaternion.Euler(0f, 0f, heading);
            root.localScale = Vector3.one;

            // light: hulls catch more light when they turn their topside towards the key light
            Vector2 fwd = Forward;
            float lit = 0.84f + 0.18f * Mathf.Clamp01(Vector2.Dot(fwd, light.normalized) * 0.5f + 0.5f);
            // far ships sink into the dark (atmospheric depth)
            float haze = Mathf.Lerp(1f, 0.72f, Mathf.InverseLerp(1.2f, 3.5f, depth));
            hull.color = new Color(tint.r * lit * haze, tint.g * lit * haze, tint.b * lit * haze, alpha);
            Fit(hull, Vector2.zero, new Vector2(size, size));

            // thrust from the real acceleration along the hull axis
            float along = Vector2.Dot(accel, fwd) / cls.accelRef;
            float lateral = Mathf.Abs(angVel) / Mathf.Max(1f, cls.turnRate);
            float speed = vel.magnitude;
            float main = Mathf.Clamp01(cls.idleThrust * Mathf.Clamp01(speed / 120f) + Mathf.Max(0f, along));
            float brake = Mathf.Clamp01(-along * 1.3f);
            float flicker = 0.92f + 0.08f * Mathf.PerlinNoise(Time.unscaledTime * 22f, phase);
            Vector2 eng = cls.engine * size;
            Fit(engineGlow, eng, Vector2.one * size * cls.glow * (0.6f + 0.6f * main));
            engineGlow.color = Theme.A(cls.engineColor, alpha * (0.25f + 0.65f * main) * flicker);
            float plen = size * cls.plume * main * flicker;
            Fit(plume, eng + new Vector2(0f, size * 0.02f), new Vector2(size * 0.22f * (0.7f + 0.3f * main), Mathf.Max(1f, plen)));
            plume.color = Theme.A(cls.engineColor, alpha * Mathf.Clamp01(main * 1.2f - 0.15f) * 0.85f);
            // braking: small paired flares at the nose, never a light ball over the hull
            Fit(retro, new Vector2(0f, size * 0.44f), Vector2.one * size * 0.14f * (0.5f + 0.5f * brake));
            retro.color = Theme.A(Color.Lerp(cls.engineColor, Color.white, 0.3f), alpha * brake * 0.5f);
            float rcs = Mathf.Clamp01(lateral * 1.4f - 0.1f);
            bool left = angVel > 0f;
            Fit(rcsL, new Vector2(-size * 0.32f, size * 0.22f), Vector2.one * size * 0.18f);
            Fit(rcsR, new Vector2(size * 0.32f, size * 0.22f), Vector2.one * size * 0.18f);
            rcsL.color = Theme.A(Color.white, alpha * (left ? 0f : rcs) * 0.55f);
            rcsR.color = Theme.A(Color.white, alpha * (left ? rcs : 0f) * 0.55f);

            // navigation lights: steady rhythm, each hull out of phase with the others
            float tnow = Time.unscaledTime;
            for (int i = 0; i < lights.Length; i++)
            {
                var spec = cls.lights[i];
                float c = Mathf.Repeat((tnow + phase * 0.37f) / spec.period + spec.phase, 1f);
                float on = c < spec.duty ? 1f : 0.15f;
                Fit(lights[i], spec.pos * size, Vector2.one * Mathf.Max(3f, size * spec.size));
                lights[i].color = Theme.A(spec.color, alpha * on * haze);
            }

            // motion blur only on genuinely fast close passes
            float blur = Mathf.Clamp01((speed - cls.blur) / cls.blur);
            Vector2 back = -vel * 0.012f;
            for (int i = 0; i < ghosts.Length; i++)
            {
                Vector2 local = Rotate(back * (i + 1), -heading);
                Fit(ghosts[i], local, new Vector2(size, size));
                ghosts[i].color = new Color(hull.color.r, hull.color.g, hull.color.b, alpha * blur * (0.32f - 0.12f * i));
            }
        }

        static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        static void Fit(Graphic g, Vector2 pos, Vector2 size)
        {
            var rt = g.rectTransform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
