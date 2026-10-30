using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// All transient visual effects. Uses one particle system per effect type and emits into it
    /// (no instantiation at runtime), plus a small pool of animated sprites for lines and afterimages.
    /// </summary>
    public class FXManager : MonoBehaviour
    {
        // Sorting: background < enemies(0) < FX(12) < player(10..15) < enemy bullets(20)
        const int SortSmoke = 3;
        const int SortFire = 12;
        const int SortSparks = 13;

        /// <summary>Particle count multiplier from the quality setting.</summary>
        public static float Density = 1f;

        static int N(float n) => Mathf.Max(1, Mathf.RoundToInt(n * Density));

        ParticleSystem fire, sparks, flash, shards, rings, smoke, embers, flares, trail;
        GameDatabase db;

        // --- sprite effects ------------------------------------------------------
        class SpriteFxItem
        {
            public SpriteRenderer sr;
            public float life, age;
            public Color color;
            public Vector3 scaleFrom, scaleTo;
            public bool fade = true;
            public bool manual;   // telegraph lines are driven by their owner
        }

        readonly List<SpriteFxItem> active = new List<SpriteFxItem>(64);
        readonly Stack<SpriteFxItem> free = new Stack<SpriteFxItem>(64);
        Transform spriteRoot;

        public void Init(GameDatabase database)
        {
            db = database;
            fire = Make("Fire", db.texSoft, db.particleAdditive, SortFire, 1500, ParticleSystemRenderMode.Billboard, FadeCurve(0.25f), GrowCurve(0.55f, 1.25f));
            sparks = Make("Sparks", db.texSoft, db.particleAdditive, SortSparks, 1500, ParticleSystemRenderMode.Stretch, FadeCurve(0.1f), ShrinkCurve());
            var sr = sparks.GetComponent<ParticleSystemRenderer>();
            sr.velocityScale = 0.045f;
            sr.lengthScale = 1.2f;
            var lv = sparks.limitVelocityOverLifetime;
            lv.enabled = true;
            lv.limit = 0f;
            lv.dampen = 0.06f;
            flash = Make("Flash", db.texGlow, db.particleAdditive, SortFire + 1, 200, ParticleSystemRenderMode.Billboard, FadeCurve(0f), ShrinkCurve(0.35f));
            shards = Make("Shards", db.texShard, db.particleAdditive, SortFire - 1, 600, ParticleSystemRenderMode.Billboard, FadeCurve(0.5f), null);
            var slv = shards.limitVelocityOverLifetime;
            slv.enabled = true;
            slv.limit = 0f;
            slv.dampen = 0.025f;
            rings = Make("Rings", db.texRing, db.particleAdditive, SortFire, 100, ParticleSystemRenderMode.Billboard, FadeCurve(0.15f), GrowCurve(0.15f, 1f));
            smoke = Make("Smoke", db.texSmoke, db.particleAlpha, SortSmoke, 400, ParticleSystemRenderMode.Billboard, FadeCurve(0.2f), GrowCurve(0.7f, 1.6f));
            embers = Make("Embers", db.texSoft, db.particleAdditive, SortSparks, 800, ParticleSystemRenderMode.Billboard, FadeCurve(0.3f), ShrinkCurve());
            var elv = embers.limitVelocityOverLifetime;
            elv.enabled = true;
            elv.limit = 0f;
            elv.dampen = 0.03f;
            flares = Make("Flares", db.texFlare, db.particleAdditive, SortSparks + 1, 60, ParticleSystemRenderMode.Billboard, FadeCurve(0f), ShrinkCurve(0.2f));
            trail = Make("Trail", db.texSoft, db.particleAdditive, 9, 1200, ParticleSystemRenderMode.Billboard, FadeCurve(0f), ShrinkCurve());

            spriteRoot = new GameObject("SpriteFX").transform;
            spriteRoot.SetParent(transform, false);
            for (int i = 0; i < 48; i++) free.Push(CreateItem());
        }

        static AnimationCurve FadeCurve(float holdUntil)
        {
            return new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(Mathf.Max(0.01f, holdUntil), 1f), new Keyframe(1f, 0f));
        }

        static AnimationCurve GrowCurve(float from, float to)
        {
            return new AnimationCurve(new Keyframe(0f, from, 0f, 3f), new Keyframe(1f, to, 0f, 0f));
        }

        static AnimationCurve ShrinkCurve(float end = 0f)
        {
            return new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, end));
        }

        ParticleSystem Make(string n, Texture2D tex, Material mat, int order, int max, ParticleSystemRenderMode mode, AnimationCurve alpha, AnimationCurve size)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = 1f;
            main.duration = 1f;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            var aKeys = new List<GradientAlphaKey>();
            foreach (var k in alpha.keys) aKeys.Add(new GradientAlphaKey(k.value, k.time));
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, aKeys.ToArray());
            col.color = g;

            if (size != null)
            {
                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, size);
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = mode;
            var m = new Material(mat) { mainTexture = tex };
            r.sharedMaterial = m;
            r.sortingOrder = order;
            r.maxParticleSize = 4f;
            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector2 pos, Vector2 vel, float size, float life, Color color, float rot = 0f, float angVel = 0f)
        {
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = vel,
                startSize = size,
                startLifetime = life,
                startColor = color,
                rotation = rot,
                angularVelocity = angVel
            };
            ps.Emit(ep, 1);
        }

        static Vector2 RandDir() => Random.insideUnitCircle.normalized;

        // ------------------------------------------------------------------ public effects
        public void Explosion(Vector2 p, ExplosionSize size, Color c)
        {
            float s = size == ExplosionSize.Small ? 1f : size == ExplosionSize.Medium ? 1.45f : 2.2f;
            Color hot = Color.Lerp(c, new Color(1f, 0.95f, 0.8f), 0.55f);
            Emit(flash, p, Vector2.zero, 3.2f * s, 0.16f, hot);
            int fireCount = N(7 * s * s);
            for (int i = 0; i < fireCount; i++)
            {
                Vector2 d = RandDir();
                float sp = Random.Range(0.6f, 3.2f) * s;
                Emit(fire, p + d * Random.Range(0f, 0.3f) * s, d * sp, Random.Range(0.5f, 1.1f) * s, Random.Range(0.28f, 0.55f) * Mathf.Sqrt(s),
                    Color.Lerp(c, hot, Random.value * 0.6f));
            }
            int sparkCount = N(12 * s);
            for (int i = 0; i < sparkCount; i++)
            {
                Vector2 d = RandDir();
                Emit(sparks, p, d * Random.Range(5f, 15f) * Mathf.Sqrt(s), Random.Range(0.09f, 0.17f), Random.Range(0.25f, 0.55f), hot);
            }
            int shardCount = N(4 * s);
            for (int i = 0; i < shardCount; i++)
            {
                Vector2 d = RandDir();
                Emit(shards, p, d * Random.Range(2f, 7f) * s, Random.Range(0.12f, 0.3f) * s, Random.Range(0.5f, 1.1f), Color.Lerp(c, Color.white, 0.25f), Random.Range(0f, 360f), Random.Range(-720f, 720f));
            }
            Emit(rings, p, Vector2.zero, 3.4f * s, 0.38f + 0.1f * s, Color.Lerp(c, Color.white, 0.3f) * 0.9f);
            int smokeCount = N(2 * s * s);
            for (int i = 0; i < smokeCount; i++)
                Emit(smoke, p + Random.insideUnitCircle * 0.4f * s, RandDir() * Random.Range(0.2f, 0.8f), Random.Range(1.0f, 1.8f) * s, Random.Range(0.9f, 1.5f),
                    new Color(0.12f, 0.08f, 0.2f, 0.45f), Random.Range(0f, 360f), Random.Range(-40f, 40f));
            int emberCount = N(6 * s);
            for (int i = 0; i < emberCount; i++)
                Emit(embers, p, RandDir() * Random.Range(1f, 4f), Random.Range(0.05f, 0.1f), Random.Range(0.7f, 1.6f), hot);
            if (size == ExplosionSize.Large) Emit(flares, p, Vector2.zero, 4.5f, 0.35f, hot);
        }

        public void Hit(Vector2 p, Color c, Vector2 dir, float intensity = 1f)
        {
            Color hot = Color.Lerp(c, Color.white, 0.6f);
            Emit(flash, p, Vector2.zero, 0.9f * intensity, 0.07f, hot);
            int n = Mathf.RoundToInt(4 * intensity);
            for (int i = 0; i < n; i++)
            {
                Vector2 d = (dir.normalized + Random.insideUnitCircle * 0.9f).normalized;
                Emit(sparks, p, d * Random.Range(4f, 10f), Random.Range(0.06f, 0.11f), Random.Range(0.12f, 0.28f), hot);
            }
        }

        public void MuzzleFlash(Vector2 p, Color c, float size)
        {
            Emit(flash, p, Vector2.zero, size, 0.06f, c);
        }

        public void Flash(Vector2 p, float size, Color c, float life)
        {
            Emit(flash, p, Vector2.zero, size, life, c);
        }

        public void Shockwave(Vector2 p, float size, Color c, float life = 0.5f)
        {
            Emit(rings, p, Vector2.zero, size, life, c);
        }

        public void Sparks(Vector2 p, int count, Color c, float speed)
        {
            for (int i = 0; i < count; i++)
                Emit(sparks, p, RandDir() * Random.Range(0.4f, 1f) * speed, Random.Range(0.07f, 0.14f), Random.Range(0.2f, 0.5f), c);
        }

        public void Embers(Vector2 p, int count, Color c, float speed, float spread = 0.2f)
        {
            for (int i = 0; i < count; i++)
                Emit(embers, p + Random.insideUnitCircle * spread, RandDir() * Random.Range(0.2f, 1f) * speed, Random.Range(0.04f, 0.1f), Random.Range(0.4f, 1.0f), c);
        }

        public void Trail(Vector2 p, Vector2 vel, float size, float life, Color c)
        {
            Emit(trail, p, vel, size, life, c);
        }

        /// <summary>Large chained explosion for boss deaths.</summary>
        public void MegaExplosion(Vector2 p, Color c)
        {
            Explosion(p, ExplosionSize.Large, c);
            Emit(flash, p, Vector2.zero, 14f, 0.5f, Color.white);
            Emit(flares, p, Vector2.zero, 12f, 0.6f, Color.white);
            Emit(rings, p, Vector2.zero, 22f, 0.9f, Color.Lerp(c, Color.white, 0.5f));
            Emit(rings, p, Vector2.zero, 14f, 0.7f, c);
            for (int i = 0, n = N(70); i < n; i++)
            {
                Vector2 d = RandDir();
                Emit(sparks, p, d * Random.Range(8f, 26f), Random.Range(0.12f, 0.25f), Random.Range(0.5f, 1.2f), Color.Lerp(c, Color.white, 0.6f));
            }
            for (int i = 0; i < 30; i++)
            {
                Vector2 d = RandDir();
                Emit(shards, p, d * Random.Range(3f, 12f), Random.Range(0.25f, 0.6f), Random.Range(1f, 2f), Color.Lerp(c, Color.white, 0.3f), Random.Range(0f, 360f), Random.Range(-500f, 500f));
            }
            for (int i = 0, n = N(40); i < n; i++)
            {
                Vector2 d = RandDir();
                Emit(fire, p + d * Random.Range(0f, 1.5f), d * Random.Range(1f, 6f), Random.Range(1.2f, 2.8f), Random.Range(0.5f, 1.1f), Color.Lerp(c, new Color(1f, 0.9f, 0.6f), Random.value));
            }
        }

        // ------------------------------------------------------------------ sprite fx
        SpriteFxItem CreateItem()
        {
            var go = new GameObject("fx");
            go.transform.SetParent(spriteRoot, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = db.spriteAdditive;
            go.SetActive(false);
            return new SpriteFxItem { sr = sr };
        }

        SpriteFxItem Acquire()
        {
            var it = free.Count > 0 ? free.Pop() : CreateItem();
            it.sr.gameObject.SetActive(true);
            active.Add(it);
            return it;
        }

        /// <summary>A short straight beam that fades out (colony point defence, orbital lance).</summary>
        public void Beam(Vector2 from, Vector2 to, Color color, float life)
        {
            var it = Acquire();
            it.sr.sprite = db.line;
            it.sr.sortingOrder = 17;
            it.sr.color = color;
            PlaceLine(it.sr, from, to, 0.18f);
            it.scaleFrom = it.sr.transform.localScale;
            it.scaleTo = new Vector3(0.02f, it.scaleFrom.y, 1f);
            it.life = life;
            it.age = 0f;
            it.color = color;
            it.fade = true;
            it.manual = false;
        }

        /// <summary>A fading copy of a sprite (used for dash afterimages).</summary>
        public void Afterimage(Sprite sprite, Vector3 pos, Quaternion rot, Vector3 scale, Color color, float life)
        {
            var it = Acquire();
            it.sr.sprite = sprite;
            it.sr.sortingOrder = 9;
            it.sr.color = color;
            it.sr.transform.SetPositionAndRotation(pos, rot);
            it.scaleFrom = scale;
            it.scaleTo = scale * 1.08f;
            it.life = life;
            it.age = 0f;
            it.color = color;
            it.fade = true;
            it.manual = false;
        }

        /// <summary>Warning line for telegraphed attacks. Caller updates it and calls ReleaseLine.</summary>
        public SpriteRenderer AcquireLine(Color color, float width)
        {
            var it = Acquire();
            it.sr.sprite = db.line;
            it.sr.sortingOrder = 18;
            it.sr.color = color;
            it.manual = true;
            it.scaleFrom = new Vector3(width, 1f, 1f);
            return it.sr;
        }

        public void ReleaseLine(SpriteRenderer sr)
        {
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].sr == sr)
                {
                    Recycle(i);
                    return;
                }
            }
        }

        public static void PlaceLine(SpriteRenderer sr, Vector2 from, Vector2 to, float width)
        {
            Vector2 d = to - from;
            sr.transform.position = (Vector3)((from + to) * 0.5f);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
            sr.transform.localScale = new Vector3(width, d.magnitude, 1f);
        }

        void Recycle(int index)
        {
            var it = active[index];
            it.sr.gameObject.SetActive(false);
            active.RemoveAtSwap(index);
            free.Push(it);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var it = active[i];
                if (it.manual) continue;
                it.age += dt;
                float k = it.age / it.life;
                if (k >= 1f)
                {
                    Recycle(i);
                    continue;
                }
                it.sr.transform.localScale = Vector3.Lerp(it.scaleFrom, it.scaleTo, k);
                if (it.fade)
                {
                    var c = it.color;
                    c.a *= 1f - k;
                    it.sr.color = c;
                }
            }
        }

        public void ClearAll()
        {
            foreach (var ps in new[] { fire, sparks, flash, shards, rings, smoke, embers, flares, trail })
                ps.Clear();
            for (int i = active.Count - 1; i >= 0; i--) Recycle(i);
        }
    }
}
